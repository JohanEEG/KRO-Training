using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using KROTraining.Models;
using System.Net;
using System.Net.Mail;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Identity;
using KROTraining.Services;

namespace KROTraining.Controllers
{
    public class CuentaController : Controller
    {
        private readonly KroTrainingContext _context;
        private readonly IPasswordHasher<Usuario> _passwordHasher;
        private readonly IAuditoriaService _auditoriaService;

        public CuentaController(
            KroTrainingContext context,
            IPasswordHasher<Usuario> passwordHasher,
            IAuditoriaService auditoriaService)
        {
            _context = context;
            _passwordHasher = passwordHasher;
            _auditoriaService = auditoriaService;
        }

        private bool VerificarContrasena(
            Usuario usuario,
            string contrasena,
            out bool actualizarHash)
        {
            actualizarHash = false;

            if (string.IsNullOrEmpty(contrasena) ||
                string.IsNullOrEmpty(usuario.ContrasenaHash))
            {
                return false;
            }

            var almacenada = usuario.ContrasenaHash;

            bool formatoIdentity = false;

            try
            {
                var datos = Convert.FromBase64String(almacenada);

                formatoIdentity = datos.Length > 0 &&
                    (datos[0] == 0 || datos[0] == 1);
            }
            catch (FormatException)
            {
                // Las contraseñas antiguas pueden no ser Base64.
            }

            if (formatoIdentity)
            {
                try
                {
                    var resultado = _passwordHasher.VerifyHashedPassword(
                        usuario,
                        almacenada,
                        contrasena);

                    actualizarHash =
                        resultado == PasswordVerificationResult.SuccessRehashNeeded;

                    return resultado != PasswordVerificationResult.Failed;
                }
                catch (FormatException)
                {
                    return false;
                }
            }

            if (!string.Equals(
                    almacenada,
                    contrasena,
                    StringComparison.Ordinal))
            {
                return false;
            }

            actualizarHash = true;
            return true;
        }

        // GET: /Cuenta/AccesoDenegado (sin permiso para la página solicitada)
        [HttpGet]
        public IActionResult AccesoDenegado()
        {
            return View();
        }

        // GET: /Cuenta/Login
        [HttpGet]
        public IActionResult Login()
        {
            if (User.Identity!.IsAuthenticated)
            {
                return RedirectToAction("Index", "Home");
            }
            return View();
        }

        // POST: /Cuenta/Login (HU-10)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(string correo, string contrasena)
        {
            if (string.IsNullOrEmpty(correo) || string.IsNullOrEmpty(contrasena))
            {
                ModelState.AddModelError(string.Empty, "Por favor, complete todos los campos.");
                return View();
            }

            var usuario = await _context.Usuarios
                .Include(u => u.Rol)
                .FirstOrDefaultAsync(u => u.Correo == correo);

            if (usuario == null)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Correo o contraseña incorrectos.");

                return View();
            }

            if (!VerificarContrasena(
                    usuario,
                    contrasena,
                    out var actualizarHash))
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Correo o contraseña incorrectos.");

                return View();
            }

            // Una cuenta dada de baja o bloqueada no puede iniciar sesión.
            if (!string.Equals(
    usuario.Estado?.Trim(),
    "ACTIVO",
    StringComparison.OrdinalIgnoreCase))
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Su cuenta está inactiva o bloqueada. Comuníquese con la administración.");

                return View();
            }

            if (actualizarHash)
            {
                usuario.ContrasenaHash = _passwordHasher.HashPassword(
                    usuario,
                    contrasena);

                await _context.SaveChangesAsync();
            }
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, usuario.UsuarioId.ToString()),
                new Claim(ClaimTypes.Name, usuario.Nombre),
                new Claim(ClaimTypes.Email, usuario.Correo),
                new Claim(ClaimTypes.Role, usuario.Rol?.Nombre ?? "Cliente")
            };

            var claimsIdentity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(claimsIdentity));

            await _auditoriaService.RegistrarAsync(
                usuario.UsuarioId,
                "INICIO_SESION",
                "Cuenta",
                "El usuario inició sesión correctamente.",
                "EXITOSA");

            // HU-29: aviso de membresía vencida / por vencer al iniciar sesión
            if (usuario.Rol?.Nombre == "CLIENTE")
            {
                try
                {
                    var estadoMembresia = await MembresiaHelper.ObtenerEstadoAsync(_context, usuario.UsuarioId);

                    if (estadoMembresia.Estado == "VENCIDA" || estadoMembresia.Estado == "POR_VENCER")
                    {
                        await MembresiaHelper.RegistrarNotificacionAsync(_context, usuario.UsuarioId, estadoMembresia);
                        TempData["AvisoMembresia"] = estadoMembresia.Estado;
                        TempData["AvisoMensaje"] = estadoMembresia.Mensaje;
                    }
                }
                catch
                {
                    TempData["ErrorNotificacion"] = "No se pudo generar la notificación de membresía.";
                }
            }

            // Todos los roles entran primero al dashboard.
            return RedirectToAction("Index", "Home");
        }

        // POST: /Cuenta/Logout (HU-11)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            if (int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var usuarioId))
            {
                await _auditoriaService.RegistrarAsync(
                    usuarioId,
                    "CIERRE_SESION",
                    "Cuenta",
                    "El usuario cerró sesión.",
                    "EXITOSA");
            }

            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Login", "Cuenta");
        }

        // ==========================================
        // REGISTRO DE NUEVA CUENTA
        // ==========================================

        [HttpGet]
        public IActionResult Registro()
        {
            if (User.Identity!.IsAuthenticated)
            {
                return RedirectToAction("Index", "Home");
            }
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Registro(string nombre, string correo, string contrasena, string? telefono)
        {
            if (string.IsNullOrEmpty(nombre) || string.IsNullOrEmpty(correo) || string.IsNullOrEmpty(contrasena))
            {
                ModelState.AddModelError(string.Empty, "Por favor, complete los campos obligatorios.");
                return View();
            }

            var existeCorreo = await _context.Usuarios.AnyAsync(u => u.Correo == correo);
            if (existeCorreo)
            {
                ModelState.AddModelError(string.Empty, "El correo electrónico ya se encuentra registrado.");
                return View();
            }

            try
            {
                var nuevoUsuario = new Usuario
                {
                    Nombre = nombre,
                    Correo = correo,
                    Telefono = telefono,
                    RolId = 3 // CLIENTE
                };
                nuevoUsuario.ContrasenaHash = _passwordHasher.HashPassword(
                nuevoUsuario,
                contrasena);
                _context.Usuarios.Add(nuevoUsuario);
                await _context.SaveChangesAsync();

                var nuevoCliente = new Cliente
                {
                    UsuarioId = nuevoUsuario.UsuarioId,
                    BadgeNumero = $"CLI-{nuevoUsuario.UsuarioId:D5}",
                    // Antes quedaba sin entrenador y no aparecía en las pantallas del entrenador
                    // (Mis clientes, asignar rutina, seguimiento, recomendaciones).
                    EntrenadorId = await EntrenadorHelper.ElegirEntrenadorConMenosClientesAsync(_context)
                };
                _context.Clientes.Add(nuevoCliente);

                // Todo cliente nuevo recibe una membresía vigente por 1 mes.
                await MembresiaHelper.CrearMembresiaDeBienvenidaAsync(_context, nuevoUsuario.UsuarioId);

                var visitante = new Visitante
                {
                    Nombre = nombre,
                    Correo = correo,
                    Telefono = telefono,
                    FechaRegistro = DateTime.Now,
                    ConvertidoCliente = true,
                    UsuarioId = nuevoUsuario.UsuarioId
                };
                _context.Visitantes.Add(visitante);

                await _context.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                var mensajeError = ex.InnerException?.Message ?? ex.Message;
                ModelState.AddModelError(string.Empty, $"Ocurrió un error al procesar el registro: {mensajeError}");
                return View();
            }

            TempData["Mensaje"] = "Cuenta creada exitosamente. Ahora puede iniciar sesión.";
            return RedirectToAction(nameof(Login));
        }

        // ==========================================
        // PERFIL Y DATOS PERSONALES
        // ==========================================

        [HttpGet]
        public async Task<IActionResult> Perfil()
        {
            var usuarioIdString = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(usuarioIdString) || !int.TryParse(usuarioIdString, out int usuarioId))
            {
                return RedirectToAction("Login", "Cuenta");
            }

            var usuario = await _context.Usuarios
                .Include(u => u.Rol)
                .Include(u => u.Cliente)
                .Include(u => u.Entrenador)
                .Include(u => u.FichaMedica)
                .FirstOrDefaultAsync(u => u.UsuarioId == usuarioId);

            if (usuario == null)
            {
                return NotFound();
            }

            return View(usuario);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ActualizarPerfil(string nombre, string? cedula, string? telefono, string? fotoPerfil)
        {
            var usuarioIdString = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(usuarioIdString) || !int.TryParse(usuarioIdString, out int usuarioId))
            {
                return RedirectToAction("Login", "Cuenta");
            }

            var usuario = await _context.Usuarios.FindAsync(usuarioId);
            if (usuario == null)
            {
                return NotFound();
            }

            nombre = (nombre ?? string.Empty).Trim();
            telefono = string.IsNullOrWhiteSpace(telefono) ? null : telefono.Trim();
            fotoPerfil = string.IsNullOrWhiteSpace(fotoPerfil) ? null : fotoPerfil.Trim();

            // Campos obligatorios incompletos.
            if (string.IsNullOrEmpty(nombre))
            {
                TempData["Error"] = "El nombre completo es obligatorio.";
                return RedirectToAction(nameof(Perfil));
            }

            if (nombre.Length > 150)
            {
                TempData["Error"] = "El nombre completo no puede superar los 150 caracteres.";
                return RedirectToAction(nameof(Perfil));
            }

            // Datos con formato inválido.
            if (telefono != null && !Regex.IsMatch(telefono, @"^\+?[0-9 \-]{8,20}$"))
            {
                TempData["Error"] = "El teléfono debe tener entre 8 y 20 dígitos y solo puede incluir +, espacios o guiones.";
                return RedirectToAction(nameof(Perfil));
            }

            if (fotoPerfil != null)
            {
                bool urlValida = Uri.TryCreate(fotoPerfil, UriKind.Absolute, out var uri) &&
                    (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);

                if (!urlValida)
                {
                    TempData["Error"] = "La fotografía debe ser un enlace válido que comience con http:// o https://.";
                    return RedirectToAction(nameof(Perfil));
                }
            }

            usuario.Nombre = nombre;
            usuario.Cedula = cedula;
            usuario.Telefono = telefono;

            if (fotoPerfil != null)
            {
                usuario.FotoPerfil = fotoPerfil;
            }

            _context.Update(usuario);
            await _context.SaveChangesAsync();

            TempData["Mensaje"] = "Datos personales actualizados correctamente.";
            return RedirectToAction(nameof(Perfil));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ActualizarFichaMedica(string? contactoEmergencia, string? alergias, string? padecimientos, string? medicamentos)
        {
            // El usuario se toma siempre de la sesión, nunca del formulario.
            if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out int usuarioId))
            {
                return RedirectToAction("Login", "Cuenta");
            }

            contactoEmergencia = LimpiarTexto(contactoEmergencia);
            alergias = LimpiarTexto(alergias);
            padecimientos = LimpiarTexto(padecimientos);
            medicamentos = LimpiarTexto(medicamentos);

            if (contactoEmergencia != null && contactoEmergencia.Length > 200)
            {
                TempData["Error"] = "El contacto de emergencia no puede superar los 200 caracteres.";
                return RedirectToAction(nameof(Perfil));
            }

            var cliente = await _context.Clientes.FirstOrDefaultAsync(c => c.UsuarioId == usuarioId);
            if (cliente != null)
            {
                cliente.ContactoEmergencia = contactoEmergencia;
                cliente.Alergias = alergias;
                cliente.Padecimientos = padecimientos;
                cliente.Medicamentos = medicamentos;

                _context.Clientes.Update(cliente);
            }
            else
            {
                // Personal (administrador, entrenador, empleado): ficha en FICHA_MEDICA.
                var ficha = await _context.FichasMedicas.FirstOrDefaultAsync(f => f.UsuarioId == usuarioId);
                if (ficha == null)
                {
                    ficha = new FichaMedica { UsuarioId = usuarioId };
                    _context.FichasMedicas.Add(ficha);
                }

                ficha.ContactoEmergencia = contactoEmergencia;
                ficha.Alergias = alergias;
                ficha.Padecimientos = padecimientos;
                ficha.Medicamentos = medicamentos;
            }

            await _context.SaveChangesAsync();
            TempData["Mensaje"] = "Ficha médica y de emergencia actualizada con éxito.";

            return RedirectToAction(nameof(Perfil));
        }

        private static string? LimpiarTexto(string? valor)
        {
            return string.IsNullOrWhiteSpace(valor) ? null : valor.Trim();
        }

        // ==========================================
        // SEGURIDAD Y CONTRASEÑAS
        // ==========================================

        [HttpGet]
        public IActionResult RecuperarPassword()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RecuperarPassword(string correo)
        {
            if (string.IsNullOrEmpty(correo))
            {
                TempData["Error"] = "Por favor, ingrese su correo electrónico.";
                return View();
            }

            var usuario = await _context.Usuarios.FirstOrDefaultAsync(u => u.Correo == correo);

            if (usuario != null)
            {
                try
                {
                    var smtpClient = new SmtpClient("smtp.gmail.com")
                    {
                        Port = 587,
                        Credentials = new NetworkCredential("krotraining.notificaciones@gmail.com", "pcjuxxpbntmdxmjn"),
                        EnableSsl = true,
                        UseDefaultCredentials = false
                    };

                    string urlRestablecer = $"https://{HttpContext.Request.Host}/Cuenta/RestablecerPassword?correo={WebUtility.UrlEncode(correo)}";

                    string cuerpoHtml = $@"
                    <!DOCTYPE html>
                    <html lang='es'>
                    <head>
                        <meta charset='utf-8'>
                        <style>
                            body {{ font-family: 'Segoe UI', Tahoma, Geneva, Verdana, sans-serif; background-color: #f4f6f9; margin: 0; padding: 0; }}
                            .email-wrapper {{ width: 100%; background-color: #f4f6f9; padding: 40px 0; }}
                            .email-content {{ max-width: 600px; margin: 0 auto; background-color: #ffffff; border-radius: 8px; overflow: hidden; box-shadow: 0 4px 10px rgba(0,0,0,0.05); }}
                            .email-header {{ background-color: #111111; color: #ffffff; text-align: center; padding: 30px; }}
                            .email-header h1 {{ margin: 0; font-size: 24px; font-weight: 700; letter-spacing: 1px; }}
                            .email-header h1 span {{ color: #e63946; }}
                            .email-header p {{ margin: 5px 0 0; font-size: 12px; color: #aaaaaa; letter-spacing: 2px; }}
                            .email-body {{ padding: 40px 30px; color: #333333; line-height: 1.6; }}
                            .email-body h2 {{ color: #111111; font-size: 20px; margin-top: 0; }}
                            .btn-container {{ text-align: center; margin: 30px 0; }}
                            .btn {{ background-color: #e63946; color: #ffffff !important; padding: 12px 30px; border-radius: 4px; text-decoration: none; font-weight: 600; display: inline-block; font-size: 14px; }}
                            .email-footer {{ background-color: #f8f9fa; text-align: center; padding: 20px; font-size: 12px; color: #888888; border-top: 1px solid #eeeeee; }}
                        </style>
                    </head>
                    <body>
                        <div class='email-wrapper'>
                            <div class='email-content'>
                                <div class='email-header'>
                                    <h1>KR<span>Ò</span></h1>
                                    <p>TRAINING</p>
                                </div>
                                <div class='email-body'>
                                    <h2>Restablecimiento de contraseña</h2>
                                    <p>Estimado/a <strong>{usuario.Nombre}</strong>,</p>
                                    <p>Hemos recibido una solicitud para cambiar la contraseña asociada a su cuenta en <strong>KRÒ Training</strong>.</p>
                                    <p>Para establecer una nueva contraseña de acceso de forma segura, haga clic en el siguiente botón:</p>
                                    <div class='btn-container'>
                                        <a href='{urlRestablecer}' class='btn'>Cambiar mi contraseña</a>
                                    </div>
                                    <p style='font-size: 13px; color: #666;'>Si usted no solicitó este cambio, puede ignorar este mensaje de forma segura; su cuenta permanece protegida.</p>
                                </div>
                                <div class='email-footer'>
                                    <p>&copy; 2026 KRÒ Training. Todos los derechos reservados.</p>
                                    <p>Este es un correo automático, por favor no responda a este mensaje.</p>
                                </div>
                            </div>
                        </div>
                    </body>
                    </html>";

                    var mensaje = new MailMessage
                    {
                        From = new MailAddress("krotraining.notificaciones@gmail.com", "KRÒ Training - Soporte"),
                        Subject = "Restablecimiento de contraseña - KRÒ Training",
                        Body = cuerpoHtml,
                        IsBodyHtml = true,
                    };

                    mensaje.To.Add(correo);
                    await smtpClient.SendMailAsync(mensaje);
                }
                catch (Exception ex)
                {
                    TempData["Error"] = $"Error al enviar el correo: {ex.Message}";
                    return View();
                }
            }

            TempData["Mensaje"] = "Si el correo está registrado, se han enviado las instrucciones a su bandeja de entrada.";
            return RedirectToAction(nameof(Login));
        }

        [HttpGet]
        public IActionResult RestablecerPassword(string correo)
        {
            if (string.IsNullOrEmpty(correo))
            {
                TempData["Error"] = "El enlace de recuperación no es válido.";
                return RedirectToAction("Login");
            }

            var model = new RestablecerPasswordViewModel { Correo = correo };
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RestablecerPassword(RestablecerPasswordViewModel model)
        {
            if (string.IsNullOrEmpty(model.Correo) || string.IsNullOrEmpty(model.NuevaContrasena) || string.IsNullOrEmpty(model.ConfirmarContrasena))
            {
                TempData["Error"] = "Todos los campos son obligatorios.";
                return View(model);
            }

            if (model.NuevaContrasena != model.ConfirmarContrasena)
            {
                TempData["Error"] = "Las contraseñas no coinciden.";
                return View(model);
            }

            var usuario = await _context.Usuarios.FirstOrDefaultAsync(u => u.Correo == model.Correo);
            if (usuario == null)
            {
                TempData["Error"] = "No se encontró una cuenta asociada a este correo.";
                return View(model);
            }

            usuario.ContrasenaHash = _passwordHasher.HashPassword(
            usuario,
            model.NuevaContrasena);
            _context.Update(usuario);
            await _context.SaveChangesAsync();

            TempData["Mensaje"] = "¡Contraseña actualizada con éxito! Ya puede iniciar sesión con su nueva clave.";
            return RedirectToAction(nameof(Login));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CambiarPassword(string passwordActual, string nuevoPassword)
        {
            var usuarioIdString = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(usuarioIdString) || !int.TryParse(usuarioIdString, out int usuarioId))
            {
                return RedirectToAction("Login", "Cuenta");
            }

            var usuario = await _context.Usuarios.FindAsync(usuarioId);
            if (usuario == null ||
            !VerificarContrasena(usuario, passwordActual, out _))
            {
                TempData["Error"] = "La contraseña actual es incorrecta.";
                return RedirectToAction(nameof(Perfil));
            }

            if (string.IsNullOrWhiteSpace(nuevoPassword))
            {
                TempData["Error"] = "Ingrese la nueva contraseña.";
                return RedirectToAction(nameof(Perfil));
            }

            usuario.ContrasenaHash = _passwordHasher.HashPassword(
                usuario,
                nuevoPassword);
            _context.Update(usuario);
            await _context.SaveChangesAsync();

            TempData["Mensaje"] = "Contraseña actualizada exitosamente.";
            return RedirectToAction(nameof(Perfil));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ActualizarCredenciales(string nuevoCorreo)
        {
            var usuarioIdString = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(usuarioIdString) || !int.TryParse(usuarioIdString, out int usuarioId))
            {
                return RedirectToAction("Login", "Cuenta");
            }

            var existeCorreo = await _context.Usuarios.AnyAsync(u => u.Correo == nuevoCorreo && u.UsuarioId != usuarioId);
            if (existeCorreo)
            {
                TempData["Error"] = "El correo electrónico ya está en uso por otro usuario.";
                return RedirectToAction(nameof(Perfil));
            }

            var usuario = await _context.Usuarios.FindAsync(usuarioId);
            if (usuario == null)
            {
                return NotFound();
            }

            usuario.Correo = nuevoCorreo;
            _context.Update(usuario);
            await _context.SaveChangesAsync();

            TempData["Mensaje"] = "Credenciales de acceso actualizadas correctamente. Por favor, vuelva a iniciar sesión.";
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Login", "Cuenta");
        }
    }
}