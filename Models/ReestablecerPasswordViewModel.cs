namespace KROTraining.Models
{
    public class RestablecerPasswordViewModel
    {
        // Token firmado del enlace enviado por correo; identifica al usuario.
        public string Token { get; set; } = string.Empty;

        // Solo para mostrar; el servidor no lo usa para elegir la cuenta.
        public string Correo { get; set; } = string.Empty;
        public string NuevaContrasena { get; set; } = string.Empty;
        public string ConfirmarContrasena { get; set; } = string.Empty;
    }
}