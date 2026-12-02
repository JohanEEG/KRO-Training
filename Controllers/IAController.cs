using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KRO_Training_Performance.Controllers
{
    // sin [Authorize] estas páginas se abrían sin iniciar sesión.
    [Authorize(Roles = "ADMINISTRADOR,ENTRENADOR")]
    public class IAController : Controller
    {
        public IActionResult DashboardMetas()
        {
            return View();
        }

        public IActionResult Recomendaciones()
        {
            return View();
        }

        public IActionResult ValidacionIA()
        {
            return View();
        }
    }
}