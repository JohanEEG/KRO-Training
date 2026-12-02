using System.Security.Claims;
using KROTraining.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KROTraining.Controllers
{
    // HU-35: Establecer metas personales de entrenamiento.
    // HU-36: Seguimiento del cumplimiento de metas.
    [Authorize(Roles = "CLIENTE")]
    public class MisMetasController : Controller
    {
        private const int MaxAniosMeta = 2;

        private readonly KroTrainingContext _context;
        private readonly ILogger<MisMetasController> _logger;

        public MisMetasController(
            KroTrainingContext context,
            ILogger<MisMetasController> logger)
        {
            _context = context;
            _logger = logger;
        }

        // HU-36: Ver el porcentaje de cumplimiento de mis metas.
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var clienteId = await ObtenerClienteActivoAsync();
            if (!clienteId.HasValue)
                return Forbid();

            var model = new MisMetasViewModel();

            try
            {
                var metas = await _context.Meta
                    .Where(m => m.ClienteId == clienteId.Value)
                    .OrderBy(m => m.Estado == "ACTIVA" ? 0 : 1)
                    .ThenByDescending(m => m.FechaInicio)
                    .ThenByDescending(m => m.MetaId)
                    .ToListAsync();

                var huboCambios = false;

                foreach (var meta in metas)
                {
                    var progreso = await MetaProgresoHelper.CalcularAsync(_context, meta, _logger);

                    // Actualiza el estado cuando la meta se cumplió o venció.
                    var nuevoEstado = MetaProgresoHelper.EstadoCalculado(progreso);
                    if (nuevoEstado != meta.Estado)
                    {
                        meta.Estado = nuevoEstado;
                        progreso.Estado = nuevoEstado;
                        huboCambios = true;
                    }

                    model.Metas.Add(progreso);
                }

                if (huboCambios)
                    await _context.SaveChangesAsync();
            }
            catch (Exception ex) when (
                ex is DbUpdateException ||
                ex is Microsoft.Data.SqlClient.SqlException)
            {
                _logger.LogError(ex, "Error al cargar las metas del cliente {ClienteId}.", clienteId.Value);
                ViewBag.Error = "No se pudieron cargar sus metas. Intente nuevamente.";
            }

            return View(model);
        }

        // HU-35: Formulario para crear una meta.
        [HttpGet]
        public async Task<IActionResult> Crear()
        {
            var clienteId = await ObtenerClienteActivoAsync();
            if (!clienteId.HasValue)
                return Forbid();

            await CargarPesoActualAsync(clienteId.Value);
            return View(new CrearMetaViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Crear(CrearMetaViewModel model)
        {
            var clienteId = await ObtenerClienteActivoAsync();
            if (!clienteId.HasValue)
                return Forbid();

            var hoy = DateOnly.FromDateTime(DateTime.Today);
            model.Tipo = model.Tipo?.Trim().ToUpperInvariant();

            if (!string.IsNullOrEmpty(model.Tipo) && !MetaTipos.EsValido(model.Tipo))
                ModelState.AddModelError(nameof(model.Tipo), "Seleccione un tipo de meta válido.");

            decimal? pesoActual = await CargarPesoActualAsync(clienteId.Value);

            if (MetaTipos.EsValido(model.Tipo) && model.ValorObjetivo.HasValue)
                ValidarValorObjetivo(model, pesoActual);

            if (model.FechaLimite.HasValue)
            {
                if (model.FechaLimite.Value < hoy)
                    ModelState.AddModelError(nameof(model.FechaLimite),
                        "La fecha límite no puede ser anterior a hoy.");
                else if (model.FechaLimite.Value > hoy.AddYears(MaxAniosMeta))
                    ModelState.AddModelError(nameof(model.FechaLimite),
                        $"La fecha límite no puede ser mayor a {MaxAniosMeta} años.");
            }
            else if (model.Tipo == MetaTipos.Asistencia || model.Tipo == MetaTipos.Sesiones)
            {
                ModelState.AddModelError(nameof(model.FechaLimite),
                    "Indique la fecha límite para medir esta meta.");
            }

            if (!ModelState.IsValid)
                return View(model);

            try
            {
                await using var transaccion =
                    await _context.Database.BeginTransactionAsync(
                        System.Data.IsolationLevel.Serializable);

                // Meta ya existente: misma meta activa y vigente del mismo tipo.
                var yaExiste = await _context.Meta.AnyAsync(m =>
                    m.ClienteId == clienteId.Value &&
                    m.Tipo == model.Tipo &&
                    m.Estado == "ACTIVA" &&
                    (m.FechaLimite == null || m.FechaLimite >= hoy));

                if (yaExiste)
                {
                    await transaccion.RollbackAsync();
                    ModelState.AddModelError(nameof(model.Tipo),
                        "Ya tiene una meta activa de este tipo. Complétela o cancélela antes de crear otra.");
                    return View(model);
                }

                _context.Meta.Add(new Metum
                {
                    ClienteId = clienteId.Value,
                    Tipo = model.Tipo!,
                    ValorObjetivo = model.ValorObjetivo,
                    FechaInicio = hoy,
                    FechaLimite = model.FechaLimite,
                    Estado = "ACTIVA"
                });

                await _context.SaveChangesAsync();
                await transaccion.CommitAsync();

                TempData["MensajeExito"] = "Su meta se registró correctamente.";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex) when (
                ex is DbUpdateException ||
                ex is Microsoft.Data.SqlClient.SqlException)
            {
                _logger.LogError(ex, "Error al crear una meta para el cliente {ClienteId}.", clienteId.Value);
                ModelState.AddModelError(string.Empty, "No se pudo registrar la meta. Intente nuevamente.");
                return View(model);
            }
        }

        // Cancelar una meta activa (permite crear otra del mismo tipo).
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancelar(int id)
        {
            var clienteId = await ObtenerClienteActivoAsync();
            if (!clienteId.HasValue)
                return Forbid();

            var meta = await _context.Meta.FirstOrDefaultAsync(m =>
                m.MetaId == id && m.ClienteId == clienteId.Value);

            if (meta == null)
            {
                TempData["MensajeError"] = "La meta no existe.";
                return RedirectToAction(nameof(Index));
            }

            if (meta.Estado != "ACTIVA")
            {
                TempData["MensajeError"] = "Solo se pueden cancelar metas activas.";
                return RedirectToAction(nameof(Index));
            }

            try
            {
                meta.Estado = "CANCELADA";
                await _context.SaveChangesAsync();
                TempData["MensajeExito"] = "La meta se canceló.";
            }
            catch (DbUpdateException ex)
            {
                _logger.LogError(ex, "Error al cancelar la meta {MetaId}.", id);
                TempData["MensajeError"] = "No se pudo cancelar la meta. Intente nuevamente.";
            }

            return RedirectToAction(nameof(Index));
        }

        private void ValidarValorObjetivo(CrearMetaViewModel model, decimal? pesoActual)
        {
            var valor = model.ValorObjetivo!.Value;
            var campo = nameof(model.ValorObjetivo);

            switch (model.Tipo)
            {
                case MetaTipos.Asistencia:
                    if (valor != decimal.Truncate(valor) || valor < 1 || valor > 365)
                        ModelState.AddModelError(campo,
                            "Las asistencias deben ser un número entero entre 1 y 365.");
                    break;

                case MetaTipos.Sesiones:
                    if (valor != decimal.Truncate(valor) || valor < 1 || valor > 500)
                        ModelState.AddModelError(campo,
                            "Las sesiones deben ser un número entero entre 1 y 500.");
                    break;

                case MetaTipos.Peso:
                    if (valor < 20 || valor > 300)
                        ModelState.AddModelError(campo, "El peso objetivo debe estar entre 20 y 300 kg.");
                    else if (decimal.Round(valor, 2) != valor)
                        ModelState.AddModelError(campo, "Ingrese como máximo dos decimales.");
                    else if (pesoActual.HasValue && pesoActual.Value == valor)
                        ModelState.AddModelError(campo,
                            $"Su peso actual ya es {pesoActual.Value:0.##} kg. Indique un peso objetivo distinto.");
                    break;
            }
        }

        private async Task<decimal?> CargarPesoActualAsync(int clienteId)
        {
            var peso = await _context.MedidasCorporales
                .AsNoTracking()
                .Where(m => m.ClienteId == clienteId)
                .OrderByDescending(m => m.Fecha).ThenByDescending(m => m.MedidaId)
                .Select(m => (decimal?)m.Peso)
                .FirstOrDefaultAsync();

            ViewBag.PesoActual = peso;
            return peso;
        }

        private async Task<int?> ObtenerClienteActivoAsync()
        {
            var identificador = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (!int.TryParse(identificador, out var usuarioId))
                return null;

            var clienteValido = await _context.Clientes
                .AsNoTracking()
                .AnyAsync(c =>
                    c.UsuarioId == usuarioId &&
                    c.Usuario.Estado == "ACTIVO" &&
                    c.Usuario.Rol.Nombre == "CLIENTE");

            return clienteValido ? usuarioId : null;
        }
    }
}
