using System;
using System.Threading;
using System.Threading.Tasks;
using KROTraining.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace KROTraining.Services;

public sealed class AuditoriaService : IAuditoriaService
{
    private readonly KroTrainingContext _context;
    private readonly ILogger<AuditoriaService> _logger;

    public AuditoriaService(KroTrainingContext context, ILogger<AuditoriaService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task RegistrarAsync(
        int usuarioId,
        string accion,
        string modulo,
        string descripcion,
        string resultado,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _context.Auditoria.Add(new Auditorium
            {
                UsuarioId = usuarioId,
                Accion = accion,
                Modulo = modulo,
                Descripcion = descripcion,
                Fecha = DateTime.Now,
                Resultado = resultado,
                Detalle = descripcion
            });

            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex)
        {
            _logger.LogError(ex, "No se pudo registrar la auditoría {Accion} del módulo {Modulo}.", accion, modulo);
        }
    }
}
