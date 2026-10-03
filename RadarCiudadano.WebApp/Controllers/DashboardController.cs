using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace RadarCiudadano.WebApp.Controllers
{
    public class DashboardController : Controller
    {
        // GET: Dashboard del Map
        [Authorize(Roles = "Map")]
        public IActionResult National()
        {
            return View();
        }

        [Authorize(Roles = "Administrator,Manager,Map")]
        public IActionResult Institutional()
        {
            return View();
        }
    }
}
