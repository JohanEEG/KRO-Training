using System.Linq;
using System;
using System.Security.Claims;
using System.Threading.Tasks;
using KROTraining.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KROTraining.Controllers
{
    // El cliente solo CONSULTA sus medidas. Las registra su entrenador en Seguimiento físico.
    [Authorize(Roles = "CLIENTE")]
    public class MisMedidasController : Controller
    {
        private readonly KroTrainingContext _context;

        public MisMedidasController(KroTrainingContext context)
        {
            _context = context;
        }

        // Historial de medidas (solo lectura).
        [HttpGet]
        public async Task<IActionResult> Historial()
        {
            var clienteId = await ObtenerClienteActivoAsync();

            if (!clienteId.HasValue)
                return Forbid();

            var registros = await _context.MedidasCorporales
                .AsNoTracking()
                .Where(m => m.ClienteId == clienteId.Value)
                .OrderByDescending(m => m.Fecha)
                .ThenByDescending(m => m.MedidaId)
                .ToListAsync();

            return View(registros);
        }

        // Gráfico y tabla de evolución (solo lectura).
        [HttpGet]
        public async Task<IActionResult> Evolucion()
        {
            var clienteId = await ObtenerClienteActivoAsync();

            if (!clienteId.HasValue)
                return Forbid();

            var registros = await _context.MedidasCorporales
                .AsNoTracking()
                .Where(m => m.ClienteId == clienteId.Value)
                .OrderBy(m => m.Fecha)
                .ThenBy(m => m.MedidaId)
                .Select(m => new PuntoEvolucionMedidasViewModel
                {
                    Fecha = m.Fecha,
                    Peso = m.Peso,
                    Estatura = m.Estatura,
                    Imc = m.Imc,
                    Edad = m.Edad,
                    EdadMetabolica = m.EdadMetabolica,
                    GrasaCorporalPorcentaje = m.GrasaCorporalPorcentaje,
                    MasaMuscularPorcentaje = m.MasaMuscularPorcentaje,
                    GrasaVisceralPorcentaje = m.GrasaVisceralPorcentaje,
                    Pecho = m.Pecho,
                    Cintura = m.Cintura,
                    Cadera = m.Cadera,
                    Abdomen = m.Abdomen,
                    BrazoIzquierdo = m.BrazoIzquierdo,
                    BrazoDerecho = m.BrazoDerecho,
                    PiernaDerecha = m.PiernaDerecha,
                    PiernaIzquierda = m.PiernaIzquierda,
                    PantorrillaIzquierda = m.PantorrillaIzquierda,
                    PantorrillaDerecha = m.PantorrillaDerecha
                })
                .ToListAsync();

            return View(new EvolucionMedidasViewModel
            {
                Registros = registros
            });
        }

        private async Task<int?> ObtenerClienteActivoAsync()
        {
            var identificador =
                User.FindFirstValue(ClaimTypes.NameIdentifier);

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
