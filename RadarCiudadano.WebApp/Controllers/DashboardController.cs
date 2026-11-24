using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using RadarCiudadano.Core.Application.DTOs.Dashboard;
using RadarCiudadano.Core.Application.Helpers;
using RadarCiudadano.Core.Application.Interfaces;

namespace RadarCiudadano.WebApp.Controllers
{
    public class DashboardController : Controller
    {
        private readonly IAccountServiceForWebApp _accountService;
        private readonly IDashboardService _dashboardService;
        private readonly IInstitutionService _institutionService;

        public DashboardController(
            IAccountServiceForWebApp accountService,
            IDashboardService dashboardService,
            IInstitutionService institutionService)
        {
            _accountService = accountService;
            _dashboardService = dashboardService;
            _institutionService = institutionService;
        }

        // ------------------------------------------------------------------ Nacional (solo MAP)

        [HttpGet]
        [Authorize(Roles = "Map")]
        public IActionResult National()
        {
            return View();
        }

        [HttpGet]
        [Authorize(Roles = "Map")]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public async Task<IActionResult> NationalData(string? range, DateOnly? from, DateOnly? to)
        {
            var (fromUtc, toUtc) = ResolveRange(range, from, to);

            // RN-08: el servicio solo devuelve conteos y términos agregados.
            var data = await _dashboardService.GetNationalAsync(new DashboardFilterDto(null, fromUtc, toUtc));
            return Json(data);
        }

        // ------------------------------------------------ Institucional (Gestor, Administrador, MAP)

        [HttpGet]
        [Authorize(Roles = "Administrator,Manager,Map")]
        public async Task<IActionResult> Institutional(int? institutionId)
        {
            if (User.IsInRole("Map"))
            {
                // El MAP elige qué institución ver (solo indicadores, sin detalle de casos).
                var institutions = (await _institutionService.GetAllListDto())
                    .Where(i => i.IsActive)
                    .OrderBy(i => i.Name)
                    .ToList();

                ViewData["Institutions"] = institutions
                    .Select(i => new SelectListItem(i.Name, i.Id.ToString()))
                    .ToList();

                ViewData["SelectedInstitutionId"] = institutionId is int id && institutions.Any(i => i.Id == id)
                    ? id
                    : institutions.FirstOrDefault()?.Id;
            }

            return View();
        }

        [HttpGet]
        [Authorize(Roles = "Administrator,Manager,Map")]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public async Task<IActionResult> InstitutionalData(string? range, DateOnly? from, DateOnly? to, int? institutionId)
        {
            int scope;

            if (User.IsInRole("Map"))
            {
                if (institutionId is null || await _institutionService.GetDtoById(institutionId.Value) is null)
                {
                    return NotFound(new { error = "Selecciona una institución." });
                }

                scope = institutionId.Value;
            }
            else
            {
                // RN-07: la institución sale de la sesión, nunca del parámetro de la URL.
                var user = await _accountService.GetCurrentUserAsync();
                if (user?.InstitucionId is null)
                {
                    return Forbid();
                }

                scope = user.InstitucionId.Value;
            }

            var (fromUtc, toUtc) = ResolveRange(range, from, to);
            var data = await _dashboardService.GetInstitutionalAsync(new DashboardFilterDto(scope, fromUtc, toUtc));

            return Json(data);
        }

        // today | week (7 días) | month (30 días, por defecto) | year (desde el 1 de enero) | custom (from y to).
        // Las fechas son hora de República Dominicana; se convierten a UTC para filtrar.
        private static (DateTime FromUtc, DateTime ToUtcExclusive) ResolveRange(string? range, DateOnly? from, DateOnly? to)
        {
            var today = DateOnly.FromDateTime(DominicanTime.ToLocal(DateTime.UtcNow));
            DateOnly start;
            var end = today;

            switch (range)
            {
                case "today":
                    start = today;
                    break;
                case "week":
                    start = today.AddDays(-6);
                    break;
                case "year":
                    start = new DateOnly(today.Year, 1, 1);
                    break;
                case "custom" when from.HasValue && to.HasValue && from <= to && to.Value.DayNumber - from.Value.DayNumber <= 3660:
                    start = from.Value;
                    end = to.Value;
                    break;
                default:
                    start = today.AddDays(-29);
                    break;
            }

            return (DominicanTime.StartOfDayUtc(start), DominicanTime.StartOfDayUtc(end.AddDays(1)));
        }
    }
}
