using System.Net;
using System.Net.Mail;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace KROTraining.Services;

public interface ICorreoService
{
    Task EnviarAsync(string destinatario, string asunto, string cuerpoHtml, CancellationToken cancellationToken = default);

    // true si la dirección puede recibir correo de verdad; false si es una cuenta de prueba
    // (por ejemplo cliente@kro.com). A las cuentas de prueba solo les llega el aviso al buzón.
    bool EsCorreoReal(string? correo);
}

// Envío de correos de KRÒ Training (restablecer contraseña, notificaciones).
public sealed class CorreoService : ICorreoService
{
    private const string Servidor = "smtp.gmail.com";
    private const int Puerto = 587;

    // Valores por defecto (los que ya usaba el proyecto). Se pueden sobrescribir con
    // Correo:Remitente y Correo:Clave (variables de entorno Correo__Remitente / Correo__Clave).
    private const string RemitentePorDefecto = "krotraining.notificaciones@gmail.com";
    private const string ClavePorDefecto = "pcjuxxpbntmdxmjn";

    // Dominios de las cuentas inventadas del proyecto y dominios reservados para pruebas (RFC 2606).
    // Se pueden agregar más con Correo:DominiosDePrueba (lista en appsettings o variables de entorno).
    private static readonly string[] DominiosPruebaPorDefecto =
    {
        "kro.com",
        "example.com", "example.net", "example.org",
        "test.com", "prueba.com", "pruebas.com", "fake.com", "falso.com"
    };

    // Terminaciones reservadas que nunca reciben correo.
    private static readonly string[] TerminacionesPrueba = { ".test", ".example", ".invalid", ".localhost", ".local" };

    private readonly ILogger<CorreoService> _logger;
    private readonly string _remitente;
    private readonly string _clave;
    private readonly HashSet<string> _dominiosPrueba;

    public CorreoService(ILogger<CorreoService> logger, IConfiguration configuration)
    {
        _logger = logger;
        _remitente = configuration["Correo:Remitente"] is { Length: > 0 } r ? r : RemitentePorDefecto;
        _clave = configuration["Correo:Clave"] is { Length: > 0 } c ? c : ClavePorDefecto;

        _dominiosPrueba = new HashSet<string>(DominiosPruebaPorDefecto, StringComparer.OrdinalIgnoreCase);
        foreach (var dominio in configuration.GetSection("Correo:DominiosDePrueba").Get<string[]>() ?? Array.Empty<string>())
        {
            if (!string.IsNullOrWhiteSpace(dominio)) _dominiosPrueba.Add(dominio.Trim().TrimStart('@'));
        }
    }

    public bool EsCorreoReal(string? correo)
    {
        if (string.IsNullOrWhiteSpace(correo)) return false;

        MailAddress direccion;
        try
        {
            direccion = new MailAddress(correo.Trim());
        }
        catch (FormatException)
        {
            return false;
        }

        var dominio = direccion.Host.Trim().TrimEnd('.').ToLowerInvariant();
        if (!dominio.Contains('.')) return false;
        if (TerminacionesPrueba.Any(t => dominio.EndsWith(t, StringComparison.Ordinal))) return false;

        // El dominio exacto o un subdominio de un dominio de prueba (p. ej. algo.kro.com).
        return !_dominiosPrueba.Any(d => dominio == d || dominio.EndsWith("." + d, StringComparison.Ordinal));
    }

    public async Task EnviarAsync(string destinatario, string asunto, string cuerpoHtml, CancellationToken cancellationToken = default)
    {
        using var smtp = new SmtpClient(Servidor)
        {
            Port = Puerto,
            Credentials = new NetworkCredential(_remitente, _clave),
            EnableSsl = true,
            UseDefaultCredentials = false,
            Timeout = 15000
        };

        using var mensaje = new MailMessage
        {
            From = new MailAddress(_remitente, "KRÒ Training - Soporte"),
            Subject = asunto,
            Body = cuerpoHtml,
            IsBodyHtml = true
        };
        mensaje.To.Add(destinatario);

        // SmtpClient.Timeout no aplica a SendMailAsync: se limita con un token propio.
        using var limite = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        limite.CancelAfter(TimeSpan.FromSeconds(20));

        try
        {
            await smtp.SendMailAsync(mensaje, limite.Token);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "No se pudo enviar el correo '{Asunto}' a un destinatario.", asunto);
            throw;
        }
    }

    // Plantilla HTML común (mismo estilo que el correo de restablecimiento).
    public static string Plantilla(string titulo, string contenidoHtml) => $@"
<!DOCTYPE html>
<html lang='es'>
<head><meta charset='utf-8'></head>
<body style='margin:0; padding:0; background:#f4f6f9; font-family:Segoe UI, Tahoma, Arial, sans-serif;'>
  <div style='width:100%; background:#f4f6f9; padding:40px 0;'>
    <div style='max-width:600px; margin:0 auto; background:#ffffff; border-radius:8px; overflow:hidden;'>
      <div style='background:#111111; color:#ffffff; text-align:center; padding:28px;'>
        <h1 style='margin:0; font-size:24px; letter-spacing:1px;'>KR<span style='color:#e63946;'>Ò</span></h1>
        <p style='margin:4px 0 0; font-size:12px; color:#aaaaaa; letter-spacing:2px;'>TRAINING</p>
      </div>
      <div style='padding:32px 28px; color:#333333; line-height:1.6;'>
        <h2 style='margin-top:0; color:#111111; font-size:20px;'>{titulo}</h2>
        {contenidoHtml}
      </div>
      <div style='background:#f8f9fa; text-align:center; padding:16px; font-size:12px; color:#888888; border-top:1px solid #eeeeee;'>
        <p style='margin:0;'>&copy; 2026 KRÒ Training. Este es un correo automático, por favor no responda a este mensaje.</p>
      </div>
    </div>
  </div>
</body>
</html>";
}
