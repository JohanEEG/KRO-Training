using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using KROTraining.Models;
using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using KROTraining.Services;

namespace KROTraining.Controllers
{
    // el controlador no tenía [Authorize]; cualquiera (incluso sin sesión) podía ver y modificar clientes.
    [Authorize(Roles = "ADMINISTRADOR,ENTRENADOR")]
    public class ClientesController : Controller
    {
        private readonly KroTrainingContext _context;
        private readonly IAuditoriaService _auditoriaService;

        public ClientesController(KroTrainingContext context, IAuditoriaService auditoriaService)
        {
            _context = context;
            _auditoriaService = auditoriaService;
        }

        // Método auxiliar para redirigir o recargar según el rol del usuario autenticado
        private IActionResult RedirigirSegunRol()
        {
            if (User.IsInRole("ENTRENADOR") || User.IsInRole("Entrenador"))
            {
                return RedirectToAction(nameof(MisClientes));
            }
            return RedirectToAction(nameof(Index));
        }

        // GET: Clientes (Búsqueda por nombre, cédula o badge + Filtro Estado + Paginación)
        public async Task<IActionResult> Index(string buscar, string filtroEstado = "TODOS", int pagina = 1)
        {
            int registrosPorPagina = 10;

            var query = _context.Clientes
                .Include(c => c.Usuario)
                .AsQueryable();

            // 1. Filtro por Búsqueda (Nombre, Cédula o Badge)
            if (!string.IsNullOrEmpty(buscar))
            {
                query = query.Where(c => (c.Usuario != null && c.Usuario.Nombre.Contains(buscar))
                                      || (c.Usuario != null && c.Usuario.Cedula != null && c.Usuario.Cedula.Contains(buscar))
                                      || (c.BadgeNumero != null && c.BadgeNumero.Contains(buscar)));
            }

            // 2. Filtro por Estado (Maneja el Estado desde la navegación a Usuario)
            if (!string.IsNullOrEmpty(filtroEstado) && !filtroEstado.Equals("TODOS", StringComparison.OrdinalIgnoreCase))
            {
                if (filtroEstado.Equals("ACTIVO", StringComparison.OrdinalIgnoreCase) || filtroEstado.Equals("Activo", StringComparison.OrdinalIgnoreCase))
                {
                    query = query.Where(c => c.Usuario != null &&
                        (c.Usuario.Estado == "ACTIVO" || c.Usuario.Estado == "Activo" || c.Usuario.Estado == "1" || string.IsNullOrEmpty(c.Usuario.Estado)));
                }
                else if (filtroEstado.Equals("INACTIVO", StringComparison.OrdinalIgnoreCase) || filtroEstado.Equals("Inactivo", StringComparison.OrdinalIgnoreCase))
                {
                    query = query.Where(c => c.Usuario != null &&
                        (c.Usuario.Estado == "INACTIVO" || c.Usuario.Estado == "Inactivo" || c.Usuario.Estado == "0"));
                }
            }

            // 3. Paginación
            int totalRegistros = await query.CountAsync();
            int totalPaginas = (int)Math.Ceiling((double)totalRegistros / registrosPorPagina);

            var clientes = await query
                .OrderByDescending(c => c.UsuarioId)
                .Skip((pagina - 1) * registrosPorPagina)
                .Take(registrosPorPagina)
                .ToListAsync();

            ViewBag.TotalPaginas = totalPaginas > 0 ? totalPaginas : 1;
            ViewBag.PaginaActual = pagina;
            ViewBag.FiltroEstado = filtroEstado;
            ViewBag.Buscar = buscar;

            return View(clientes);
        }

        // GET: Clientes/MisClientes (HU-79: Visualizar lista de clientes asignados al entrenador autenticado)
        [Authorize(Roles = "ENTRENADOR,Entrenador")]
        public async Task<IActionResult> MisClientes(string buscar, string filtroEstado = "TODOS", int pagina = 1)
        {
            int registrosPorPagina = 10;

            var usuarioIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (string.IsNullOrEmpty(usuarioIdClaim) || !int.TryParse(usuarioIdClaim, out int entrenadorId))
            {
                return Challenge();
            }

            var query = _context.Clientes
                .Include(c => c.Usuario)
                .Where(c => c.EntrenadorId == entrenadorId)
                .AsQueryable();

            if (!string.IsNullOrEmpty(buscar))
            {
                query = query.Where(c => (c.Usuario != null && c.Usuario.Nombre.Contains(buscar))
                                      || (c.Usuario != null && c.Usuario.Cedula != null && c.Usuario.Cedula.Contains(buscar))
                                      || (c.BadgeNumero != null && c.BadgeNumero.Contains(buscar)));
            }

            // Mismo filtro de estado que el administrador.
            if (!string.IsNullOrEmpty(filtroEstado) && !filtroEstado.Equals("TODOS", StringComparison.OrdinalIgnoreCase))
            {
                if (filtroEstado.Equals("ACTIVO", StringComparison.OrdinalIgnoreCase) || filtroEstado.Equals("Activo", StringComparison.OrdinalIgnoreCase))
                {
                    query = query.Where(c => c.Usuario != null &&
                        (c.Usuario.Estado == "ACTIVO" || c.Usuario.Estado == "Activo" || c.Usuario.Estado == "1" || string.IsNullOrEmpty(c.Usuario.Estado)));
                }
                else if (filtroEstado.Equals("INACTIVO", StringComparison.OrdinalIgnoreCase) || filtroEstado.Equals("Inactivo", StringComparison.OrdinalIgnoreCase))
                {
                    query = query.Where(c => c.Usuario != null &&
                        (c.Usuario.Estado == "INACTIVO" || c.Usuario.Estado == "Inactivo" || c.Usuario.Estado == "0"));
                }
            }

            int totalRegistros = await query.CountAsync();
            int totalPaginas = (int)Math.Ceiling((double)totalRegistros / registrosPorPagina);

            var clientes = await query
                .OrderByDescending(c => c.UsuarioId)
                .Skip((pagina - 1) * registrosPorPagina)
                .Take(registrosPorPagina)
                .ToListAsync();

            ViewBag.TotalPaginas = totalPaginas > 0 ? totalPaginas : 1;
            ViewBag.PaginaActual = pagina;
            ViewBag.FiltroEstado = filtroEstado;
            ViewBag.Buscar = buscar;

            return View("Index", clientes);
        }

        // GET: Clientes/Perfil/5 (Expediente y Ficha Médica del Cliente - HU-80)
        public async Task<IActionResult> Perfil(int? id)
        {
            if (id == null) return NotFound();

            var cliente = await _context.Clientes
                .Include(c => c.Usuario)
                .Include(c => c.Entrenador!).ThenInclude(e => e.Usuario)
                .FirstOrDefaultAsync(m => m.UsuarioId == id);

            if (cliente == null) return NotFound();

            if (EsClienteAjenoAlEntrenador(cliente)) return Forbid();

            // Metas del cliente (solo lectura para el entrenador y el administrador).
            ViewBag.Metas = await _context.Meta
                .AsNoTracking()
                .Where(m => m.ClienteId == cliente.UsuarioId)
                .OrderByDescending(m => m.FechaInicio)
                .ThenByDescending(m => m.MetaId)
                .ToListAsync();

            return View(cliente);
        }

        // GET: Clientes/Crear
        public async Task<IActionResult> Crear()
        {
            await CargarEntrenadoresAsync();
            return View();
        }

        private async Task CargarEntrenadoresAsync() =>
            ViewBag.Entrenadores = await EntrenadorHelper.ListarActivosAsync(_context);

        private int? UsuarioActualId() =>
            int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;

        // Entrenador del cliente: si lo crea un entrenador, queda asignado a él; si lo crea el
        // administrador, el que elija o, si no elige, el entrenador activo con menos clientes.
        private async Task<int?> ResolverEntrenadorAsync(int? entrenadorElegido)
        {
            if (User.IsInRole("ENTRENADOR"))
            {
                var yo = UsuarioActualId();
                if (yo.HasValue && await EntrenadorHelper.EsEntrenadorActivoAsync(_context, yo.Value))
                    return yo;
            }

            if (entrenadorElegido.HasValue)
            {
                if (await EntrenadorHelper.EsEntrenadorActivoAsync(_context, entrenadorElegido.Value))
                    return entrenadorElegido;

                ModelState.AddModelError("EntrenadorId", "Seleccione un entrenador activo.");
                return null;
            }

            return await EntrenadorHelper.ElegirEntrenadorConMenosClientesAsync(_context);
        }

        // POST: Clientes/Crear
        [HttpPost]
        [ValidateAntiForgeryToken]
        // los parámetros eran 'string' no anulables; con <Nullable>enable</Nullable> MVC los trata como
        // obligatorios, así que dejar vacío un campo opcional (segundo apellido, badge, teléfono) impedía
        // registrar el cliente sin mostrar ningún error.
        public async Task<IActionResult> Crear(string? Nombre, string? PrimerApellido, string? SegundoApellido, string? Cedula, string? BadgeNumero, string? Telefono, string? Correo,
            string? ContactoEmergencia, string? Padecimientos, string? Alergias, string? Medicamentos, int? EntrenadorId)
        {
            var entrenadorAsignado = await ResolverEntrenadorAsync(EntrenadorId);

            // sin validación en el servidor, textos largos o correos/badges repetidos daban error 500.
            if (string.IsNullOrWhiteSpace(PrimerApellido))
                ModelState.AddModelError("PrimerApellido", "Ingrese el primer apellido.");
            if (string.IsNullOrWhiteSpace(Cedula))
                ModelState.AddModelError("Cedula", "Ingrese la cédula.");

            string nombreCompleto = $"{Nombre?.Trim()} {PrimerApellido?.Trim()} {SegundoApellido?.Trim()}".Trim();
            await ValidarDatosClienteAsync(
                string.IsNullOrWhiteSpace(Nombre) ? null : nombreCompleto,
                Cedula, BadgeNumero, Telefono, Correo, null);

            if (ModelState.IsValid)
            {
                await using var transaccion = await _context.Database.BeginTransactionAsync();
                try
                {
                    // 1. Crear registro en la tabla USUARIO (incluye Cédula)
                    var nuevoUsuario = new Usuario
                    {
                        Nombre = nombreCompleto,
                        Cedula = Limpiar(Cedula),
                        Correo = Correo.Trim(),
                        Telefono = Limpiar(Telefono),
                        ContrasenaHash = "Temp123!",
                        Estado = "ACTIVO",
                        FechaRegistro = DateTime.Now,
                        RolId = 3 // ID del Rol Cliente
                    };

                    _context.Usuarios.Add(nuevoUsuario);
                    await _context.SaveChangesAsync();

                    // 2. Crear registro en la tabla CLIENTE (incluye BadgeNumero y perfil de salud)
                    var nuevoCliente = new Cliente
                    {
                        UsuarioId = nuevoUsuario.UsuarioId,
                        // badge_numero es UNIQUE y SQL Server solo admite un NULL: si no se indica,
                        // se genera igual que en el registro desde el login (CLI-00012).
                        BadgeNumero = Limpiar(BadgeNumero) ?? $"CLI-{nuevoUsuario.UsuarioId:D5}",
                        ContactoEmergencia = Limpiar(ContactoEmergencia),
                        Padecimientos = Limpiar(Padecimientos),
                        Alergias = Limpiar(Alergias),
                        Medicamentos = Limpiar(Medicamentos),
                        EntrenadorId = entrenadorAsignado
                    };

                    _context.Clientes.Add(nuevoCliente);

                    // Todo cliente nuevo recibe una membresía vigente por 1 mes.
                    await MembresiaHelper.CrearMembresiaDeBienvenidaAsync(_context, nuevoUsuario.UsuarioId);

                    await _context.SaveChangesAsync();
                    await transaccion.CommitAsync();

                    if (UsuarioActualId().HasValue)
                    {
                        await _auditoriaService.RegistrarAsync(
                            UsuarioActualId()!.Value,
                            "CREAR_CLIENTE",
                            "Clientes",
                            $"Se creó el cliente {nuevoUsuario.Nombre}.",
                            "EXITOSA");
                    }

                    return RedirigirSegunRol();
                }
                catch (DbUpdateException)
                {
                    await transaccion.RollbackAsync();
                    ModelState.AddModelError(string.Empty, "No se pudo registrar el cliente. Verifique que el correo y el badge no estén registrados e intente nuevamente.");
                }
            }

            await CargarEntrenadoresAsync();
            return View();
        }

        private static string? Limpiar(string? valor) =>
            string.IsNullOrWhiteSpace(valor) ? null : valor.Trim();

        // validación de servidor compartida por Crear y Editar (límites de las columnas y duplicados).
        private async Task ValidarDatosClienteAsync(string? nombre, string? cedula, string? badge, string? telefono, string? correo, int? usuarioIdActual)
        {
            var idActual = usuarioIdActual ?? 0;

            if (string.IsNullOrWhiteSpace(nombre))
                ModelState.AddModelError("Nombre", "Ingrese el nombre.");
            else if (nombre.Trim().Length > 150)
                ModelState.AddModelError("Nombre", "El nombre completo no puede superar los 150 caracteres.");

            if (string.IsNullOrWhiteSpace(correo))
                ModelState.AddModelError("Correo", "Ingrese el correo electrónico.");
            else if (correo.Trim().Length > 150)
                ModelState.AddModelError("Correo", "El correo no puede superar los 150 caracteres.");
            else if (!new System.ComponentModel.DataAnnotations.EmailAddressAttribute().IsValid(correo.Trim()))
                ModelState.AddModelError("Correo", "Ingrese un correo electrónico válido.");
            else
            {
                var c = correo.Trim();
                if (await _context.Usuarios.AnyAsync(u => u.Correo == c && u.UsuarioId != idActual))
                    ModelState.AddModelError("Correo", "Ya existe un usuario registrado con ese correo.");
            }

            if (!string.IsNullOrWhiteSpace(cedula) && cedula.Trim().Length > 20)
                ModelState.AddModelError("Cedula", "La cédula no puede superar los 20 caracteres.");

            if (!string.IsNullOrWhiteSpace(telefono) && telefono.Trim().Length > 30)
                ModelState.AddModelError("Telefono", "El teléfono no puede superar los 30 caracteres.");

            if (!string.IsNullOrWhiteSpace(badge))
            {
                var b = badge.Trim();
                if (b.Length > 50)
                    ModelState.AddModelError("BadgeNumero", "El badge no puede superar los 50 caracteres.");
                else if (await _context.Clientes.AnyAsync(cl => cl.BadgeNumero == b && cl.UsuarioId != idActual))
                    ModelState.AddModelError("BadgeNumero", "Ya existe un cliente con ese número de badge.");
            }
        }

        // GET: Clientes/Editar/5
        public async Task<IActionResult> Editar(int? id)
        {
            if (id == null) return NotFound();

            var cliente = await _context.Clientes
                .Include(c => c.Usuario)
                .FirstOrDefaultAsync(m => m.UsuarioId == id);

            if (cliente == null) return NotFound();
            if (EsClienteAjenoAlEntrenador(cliente)) return Forbid();

            await CargarEntrenadoresAsync();
            return View(cliente);
        }

        // Un entrenador solo puede ver o editar a sus clientes asignados.
        private bool EsClienteAjenoAlEntrenador(Cliente cliente) =>
            User.IsInRole("ENTRENADOR") &&
            int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var entrenadorId) &&
            cliente.EntrenadorId != entrenadorId;

        // POST: Clientes/Editar/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Editar(int UsuarioId, string? Nombre, string? Cedula, string? BadgeNumero, string? Telefono, string? Correo,
            string? ContactoEmergencia, string? Padecimientos, string? Alergias, string? Medicamentos, int? EntrenadorId)
        {
            var cliente = await _context.Clientes
                .Include(c => c.Usuario)
                .FirstOrDefaultAsync(c => c.UsuarioId == UsuarioId);

            // antes devolvía View(null) y la vista fallaba con un id inexistente.
            if (cliente == null) return NotFound();
            if (EsClienteAjenoAlEntrenador(cliente)) return Forbid();

            await ValidarDatosClienteAsync(Nombre, Cedula, BadgeNumero, Telefono, Correo, UsuarioId);

            // Entrenador asignado (vacío = sin asignar). Solo el administrador puede cambiarlo.
            if (User.IsInRole("ADMINISTRADOR"))
            {
                if (EntrenadorId.HasValue && !await EntrenadorHelper.EsEntrenadorActivoAsync(_context, EntrenadorId.Value))
                    ModelState.AddModelError("EntrenadorId", "Seleccione un entrenador activo.");
                else
                    cliente.EntrenadorId = EntrenadorId;
            }

            // Se aplican los valores (también para volver a mostrarlos si hay errores).
            cliente.Usuario.Nombre = Nombre?.Trim() ?? "";
            cliente.Usuario.Cedula = Limpiar(Cedula);
            cliente.Usuario.Telefono = Limpiar(Telefono);
            cliente.Usuario.Correo = Correo?.Trim() ?? "";
            cliente.BadgeNumero = Limpiar(BadgeNumero) ?? $"CLI-{cliente.UsuarioId:D5}";
            cliente.ContactoEmergencia = Limpiar(ContactoEmergencia);
            cliente.Padecimientos = Limpiar(Padecimientos);
            cliente.Alergias = Limpiar(Alergias);
            cliente.Medicamentos = Limpiar(Medicamentos);

            if (!ModelState.IsValid)
            {
                await CargarEntrenadoresAsync();
                return View(cliente);
            }

            try
            {
                await _context.SaveChangesAsync();
                return RedirigirSegunRol();
            }
            catch (DbUpdateException)
            {
                ModelState.AddModelError(string.Empty, "No se pudieron guardar los cambios. Intente nuevamente.");
                await CargarEntrenadoresAsync();
                return View(cliente);
            }
        }

        // POST: Clientes/Desactivar/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Desactivar(int id)
        {
            // antes buscaba en todos los usuarios; un entrenador podía desactivar al administrador.
            if (!await _context.Clientes.AnyAsync(c => c.UsuarioId == id)) return NotFound();

            var usuario = await _context.Usuarios.FindAsync(id);
            if (usuario != null)
            {
                usuario.Estado = "Inactivo";
                _context.Update(usuario);
                await _context.SaveChangesAsync();
            }
            return RedirigirSegunRol();
        }

        // POST: Clientes/Reactivar/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reactivar(int id)
        {
            if (!await _context.Clientes.AnyAsync(c => c.UsuarioId == id)) return NotFound();

            var usuario = await _context.Usuarios.FindAsync(id);
            if (usuario != null)
            {
                usuario.Estado = "Activo";
                _context.Update(usuario);
                await _context.SaveChangesAsync();
            }
            return RedirigirSegunRol();
        }
    }
}