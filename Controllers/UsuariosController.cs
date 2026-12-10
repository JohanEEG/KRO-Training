using KROTraining.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using KROTraining.Services;

namespace KROTraining.Controllers
{
    [Authorize(Roles = "ADMINISTRADOR")]
    public class UsuariosController : Controller
    {
        private readonly KroTrainingContext _context;
        private readonly IAuditoriaService _auditoriaService;

        public UsuariosController(KroTrainingContext context, IAuditoriaService auditoriaService)
        {
            _context = context;
            _auditoriaService = auditoriaService;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            if (!await EsAdministradorActivoAsync())
            {
                return Forbid();
            }

            var usuarios = await _context.Usuarios
                .AsNoTracking()
                .Include(u => u.Rol)
                .OrderBy(u => u.Nombre)
                .ToListAsync();

            return View(usuarios);
        }

        // POST: Usuarios/Activar/5 (Dar de alta / Reactivar usuario dado de baja)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Activar(int id)
        {
            if (!await EsAdministradorActivoAsync())
            {
                return Forbid();
            }

            var usuario = await _context.Usuarios.FindAsync(id);
            if (usuario == null)
            {
                return NotFound("El usuario no fue encontrado.");
            }

            usuario.Estado = "ACTIVO";
            _context.Update(usuario);
            await _context.SaveChangesAsync();

            var reasignados = await ReasignarSiEsEntrenadorAsync(usuario.RolId);

            await RegistrarAuditoriaAsync("ACTIVAR_USUARIO", $"Se activó el usuario {usuario.Nombre}.");

            TempData["MensajeExito"] = $"El usuario {usuario.Nombre} fue dado de alta (activado) correctamente." +
                (reasignados > 0 ? $" Se reasignaron {reasignados} cliente(s) entre los entrenadores." : "");
            return RedirectToAction(nameof(Index));
        }

        // POST: Usuarios/Desactivar/5 (Dar de baja / Inactivar usuario)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Desactivar(int id)
        {
            if (!await EsAdministradorActivoAsync())
            {
                return Forbid();
            }

            var usuario = await _context.Usuarios.FindAsync(id);
            if (usuario == null)
            {
                return NotFound("El usuario no fue encontrado.");
            }

            var identificadorActual = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (int.TryParse(identificadorActual, out var usuarioActualId) && usuario.UsuarioId == usuarioActualId)
            {
                TempData["MensajeError"] = "No puede dar de baja su propia cuenta de administrador.";
                return RedirectToAction(nameof(Index));
            }

            usuario.Estado = "INACTIVO";
            _context.Update(usuario);
            await _context.SaveChangesAsync();

            var reasignados = await ReasignarSiEsEntrenadorAsync(usuario.RolId);

            await RegistrarAuditoriaAsync("DESACTIVAR_USUARIO", $"Se desactivó el usuario {usuario.Nombre}.");

            TempData["MensajeExito"] = $"El usuario {usuario.Nombre} fue dado de baja correctamente." +
                (reasignados > 0 ? $" Se reasignaron {reasignados} cliente(s) entre los entrenadores." : "");
            return RedirectToAction(nameof(Index));
        }

        private async Task RegistrarAuditoriaAsync(string accion, string descripcion)
        {
            if (int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var usuarioId))
            {
                await _auditoriaService.RegistrarAsync(
                    usuarioId,
                    accion,
                    "Usuarios",
                    descripcion,
                    "EXITOSA");
            }
        }

        // Si el usuario es entrenador, al activarlo o darlo de baja se reparten de nuevo los clientes.
        private async Task<int> ReasignarSiEsEntrenadorAsync(int rolId)
        {
            var esEntrenador = await _context.Rols
                .AnyAsync(r => r.RolId == rolId && r.Nombre == "ENTRENADOR");

            return esEntrenador ? await EntrenadorHelper.AsignarClientesSinEntrenadorAsync(_context) : 0;
        }

        [HttpGet]
        public async Task<IActionResult> AsignarRol(int id)
        {
            if (!await EsAdministradorActivoAsync())
            {
                return Forbid();
            }

            var usuario = await _context.Usuarios
                .AsNoTracking()
                .Include(u => u.Rol)
                .SingleOrDefaultAsync(u => u.UsuarioId == id);

            if (usuario == null)
            {
                return NotFound("El usuario no fue encontrado.");
            }

            var model = new AsignarRolViewModel
            {
                UsuarioId = usuario.UsuarioId,
                Nombre = usuario.Nombre,
                Correo = usuario.Correo,
                RolActual = usuario.Rol.Nombre,
                RolId = usuario.RolId
            };

            await CargarRolesAsync(model.RolId);

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AsignarRol(
            int id,
            AsignarRolViewModel model)
        {
            if (!await EsAdministradorActivoAsync())
            {
                return Forbid();
            }

            if (id != model.UsuarioId)
            {
                return BadRequest(
                    "El identificador del usuario no coincide.");
            }

            var usuario = await _context.Usuarios
                .Include(u => u.Rol)
                .Include(u => u.Administrador)
                .Include(u => u.Entrenador)
                .Include(u => u.Cliente)
                .SingleOrDefaultAsync(u => u.UsuarioId == id);

            if (usuario == null)
            {
                return NotFound("El usuario no fue encontrado.");
            }

            model.Nombre = usuario.Nombre;
            model.Correo = usuario.Correo;
            model.RolActual = usuario.Rol.Nombre;

            if (!ModelState.IsValid)
            {
                await CargarRolesAsync(model.RolId);
                return View(model);
            }

            var rol = await _context.Rols
                .SingleOrDefaultAsync(r => r.RolId == model.RolId);

            if (rol == null)
            {
                ModelState.AddModelError(
                    nameof(model.RolId),
                    "El rol seleccionado no existe.");

                await CargarRolesAsync(model.RolId);
                return View(model);
            }

            var identificadorActual =
                User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (!int.TryParse(identificadorActual, out var usuarioActualId))
            {
                return Forbid();
            }

            if (usuario.UsuarioId == usuarioActualId &&
                rol.Nombre != "ADMINISTRADOR")
            {
                ModelState.AddModelError(
                    nameof(model.RolId),
                    "No puede quitarse su propio rol de administrador.");

                await CargarRolesAsync(model.RolId);
                return View(model);
            }

            var rolAnterior = usuario.Rol.Nombre;
            usuario.RolId = rol.RolId;

            if (rol.Nombre == "ADMINISTRADOR" &&
                usuario.Administrador == null)
            {
                usuario.Administrador = new Administrador();
            }

            if (rol.Nombre == "ENTRENADOR" &&
                usuario.Entrenador == null)
            {
                usuario.Entrenador = new Entrenador();
            }

            if (rol.Nombre == "CLIENTE" &&
                usuario.Cliente == null)
            {
                usuario.Cliente = new Cliente
                {
                    BadgeNumero = $"CLI-{usuario.UsuarioId:D5}"
                };
            }

            int clientesReasignados = 0;

            try
            {
                await _context.SaveChangesAsync();

                if (rol.Nombre == "CLIENTE")
                {
                    // Todo cliente nuevo recibe una membresía vigente por 1 mes.
                    await MembresiaHelper.CrearMembresiaDeBienvenidaAsync(_context, usuario.UsuarioId);
                    await _context.SaveChangesAsync();
                }

                // Un entrenador nuevo no cambia las asignaciones existentes. Solo se asignan los clientes
                // sin entrenador activo: un cliente nuevo o los clientes de alguien que dejó de ser entrenador.
                if (rolAnterior != rol.Nombre && (rolAnterior == "ENTRENADOR" || rol.Nombre == "CLIENTE"))
                {
                    clientesReasignados = await EntrenadorHelper.AsignarClientesSinEntrenadorAsync(_context);
                }
            }
            catch (DbUpdateConcurrencyException)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "El usuario cambió o dejó de existir. " +
                    "Vuelva al listado y revise sus datos.");

                await CargarRolesAsync(model.RolId);
                return View(model);
            }
            catch (DbUpdateException)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "No se pudo guardar la asignación. " +
                    "Recargue la página e inténtelo nuevamente.");

                await CargarRolesAsync(model.RolId);
                return View(model);
            }

            TempData["MensajeExito"] =
                "El rol del usuario se guardó correctamente." +
                (clientesReasignados > 0
                    ? $" Se reasignaron {clientesReasignados} cliente(s) entre los entrenadores."
                    : "");

            return RedirectToAction(nameof(Index));
        }

        // Antes eran maquetas que mostraban "registrado correctamente" sin guardar nada.
        // El alta real de personal está en Gestión de personal; el cambio de rol, en Usuarios.
        public IActionResult Crear()
        {
            return RedirectToAction("Crear", "GestionPersonal");
        }

        public IActionResult Editar()
        {
            return RedirectToAction(nameof(Index));
        }


        private async Task CargarRolesAsync(int? seleccionado = null)
        {
            var roles = await _context.Rols
                .AsNoTracking()
                .OrderBy(r => r.Nombre)
                .ToListAsync();

            ViewBag.Roles = new SelectList(
                roles,
                "RolId",
                "Nombre",
                seleccionado);
        }

        private async Task<bool> EsAdministradorActivoAsync()
        {
            var identificador =
                User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (!int.TryParse(identificador, out var usuarioId))
            {
                return false;
            }

            return await _context.Usuarios
                .AsNoTracking()
                .AnyAsync(u =>
                    u.UsuarioId == usuarioId &&
                    u.Estado == "ACTIVO" &&
                    u.Rol.Nombre == "ADMINISTRADOR");
        }
    }
}