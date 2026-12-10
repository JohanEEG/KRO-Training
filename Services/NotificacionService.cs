using System.Net;
using KROTraining.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace KROTraining.Services;

public interface INotificacionService
{
    // Guarda la notificación en la bandeja de cada usuario y la envía por correo (si el envío falla, la bandeja igual queda).
    Task NotificarAsync(IEnumerable<int> usuarioIds, string tipo, string asunto, string mensaje, CancellationToken cancellationToken = default);
}

public sealed class NotificacionService : INotificacionService
{
    private readonly KroTrainingContext _context;
    private readonly ICorreoService _correo;
    private readonly ILogger<NotificacionService> _logger;

    public NotificacionService(KroTrainingContext context, ICorreoService correo, ILogger<NotificacionService> logger)
    {
        _context = context;
        _correo = correo;
        _logger = logger;
    }

    public async Task NotificarAsync(
        IEnumerable<int> usuarioIds,
        string tipo,
        string asunto,
        string mensaje,
        CancellationToken cancellationToken = default)
    {
        var ids = usuarioIds.Distinct().ToList();
        if (ids.Count == 0) return;

        var ahora = DateTime.Now;
        _context.Notificacions.AddRange(ids.Select(id => new Notificacion
        {
            UsuarioId = id,
            Tipo = tipo,
            Mensaje = mensaje,
            Fecha = ahora,
            Estado = "NO_LEIDA"
        }));
        await _context.SaveChangesAsync(cancellationToken);

        var usuarios = await _context.Usuarios
            .AsNoTracking()
            .Where(u => ids.Contains(u.UsuarioId) && u.Estado == "ACTIVO")
            .Select(u => new { u.Nombre, u.Correo })
            .ToListAsync(cancellationToken);

        // Cuentas de prueba (p. ej. cliente@kro.com): solo buzón. Correos reales: buzón + correo.
        var destinatarios = usuarios.Where(u => _correo.EsCorreoReal(u.Correo)).ToList();
        if (destinatarios.Count == 0) return;

        // Los correos salen en segundo plano: la bandeja ya quedó guardada y la pantalla no espera al servidor SMTP.
        // CorreoService solo depende de un logger, así que es seguro usarlo cuando la petición ya terminó.
        var correo = _correo;
        var logger = _logger;
        _ = Task.Run(async () =>
        {
            foreach (var d in destinatarios)
            {
                var cuerpo = CorreoService.Plantilla(
                    asunto,
                    $"<p>Estimado/a <strong>{WebUtility.HtmlEncode(d.Nombre)}</strong>,</p>" +
                    $"<p>{WebUtility.HtmlEncode(mensaje)}</p>" +
                    "<p style='font-size:13px; color:#666;'>También puede verla en su bandeja de entrada dentro de KRÒ Training.</p>");

                try
                {
                    await correo.EnviarAsync(d.Correo, $"{asunto} - KRÒ Training", cuerpo);
                }
                catch (Exception ex)
                {
                    logger.LogWarning(ex, "La notificación '{Tipo}' quedó en bandeja pero no llegó por correo.", tipo);
                }
            }
        });
    }
}
