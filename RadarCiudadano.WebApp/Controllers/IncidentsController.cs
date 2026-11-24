using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RadarCiudadano.Core.Application.DTOs.Incident;
using RadarCiudadano.Core.Application.DTOs.Report;
using RadarCiudadano.Core.Application.DTOs.User;
using RadarCiudadano.Core.Application.Interfaces;
using RadarCiudadano.Core.Application.ViewModels.Incident;

namespace RadarCiudadano.WebApp.Controllers
{
    // RN-08: el MAP no entra aquí. RN-07: cada acción se limita a la institución del usuario.
    [Authorize(Roles = "Administrator,Manager")]
    public class IncidentsController : Controller
    {
        private const int PageSize = 20;

        private readonly IAccountServiceForWebApp _accountService;
        private readonly IIncidentQueryService _queryService;
        private readonly IIncidentWorkflowService _workflowService;

        public IncidentsController(
            IAccountServiceForWebApp accountService,
            IIncidentQueryService queryService,
            IIncidentWorkflowService workflowService)
        {
            _accountService = accountService;
            _queryService = queryService;
            _workflowService = workflowService;
        }

        [HttpGet]
        public async Task<IActionResult> Index(IncidentFilterViewModel filter, int page = 1)
        {
            var user = await _accountService.GetCurrentUserAsync();
            if (user?.InstitucionId is null)
            {
                return Forbid();
            }

            page = Math.Max(page, 1);

            if (!ModelState.IsValid)
            {
                ModelState.AddModelError(string.Empty, "Los filtros no son válidos.");
                filter = new IncidentFilterViewModel();
            }

            var result = await _queryService.GetPagedAsync(new IncidentFilterDto
            {
                InstitutionId = user.InstitucionId.Value,   // nunca se toma del formulario
                Status = filter.Status,
                SearchTerm = filter.SearchTerm
            }, page, PageSize);

            return View(new IncidentIndexViewModel { Incidents = result, Filter = filter });
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var user = await _accountService.GetCurrentUserAsync();
            if (user?.InstitucionId is null)
            {
                return Forbid();
            }

            var detail = await _queryService.GetDetailAsync(id, user.InstitucionId.Value);
            if (detail is null)
            {
                TempData["Error"] = "El incidente no existe.";
                return RedirectToAction(nameof(Index));
            }

            return View(detail);
        }

        // Llega desde el listado de reportes (GET con reportIds) o vacío para crearlo a mano.
        [HttpGet]
        public async Task<IActionResult> Create(List<int>? reportIds)
        {
            var user = await _accountService.GetCurrentUserAsync();
            if (user?.InstitucionId is null)
            {
                return Forbid();
            }

            var model = new SaveIncidentViewModel { ReportIds = reportIds?.Distinct().ToList() ?? [] };
            await LoadSelectionAsync(model, user.InstitucionId.Value);
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(SaveIncidentViewModel model)
        {
            var user = await _accountService.GetCurrentUserAsync();
            if (user?.InstitucionId is null)
            {
                return Forbid();
            }

            if (ModelState.IsValid)
            {
                var result = await _workflowService.CreateAsync(
                    new CreateIncidentDto { Title = model.Title, ReportIds = model.ReportIds },
                    ActorOf(user));

                if (result.Success)
                {
                    TempData["Success"] = "Incidente creado.";
                    return RedirectToAction(nameof(Details), new { id = result.Id });
                }

                ModelState.AddModelError(string.Empty, result.Error ?? "No se pudo crear el incidente.");
            }

            await LoadSelectionAsync(model, user.InstitucionId.Value);
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> LinkReport(int id, string? trackingCode, bool moveIfLinked)
        {
            var user = await _accountService.GetCurrentUserAsync();
            if (user?.InstitucionId is null)
            {
                return Forbid();
            }

            var result = await _workflowService.LinkReportAsync(id, trackingCode, moveIfLinked, ActorOf(user));
            return Finish(result, "Reporte agregado al incidente.", id);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UnlinkReport(int id, int reportId)
        {
            var user = await _accountService.GetCurrentUserAsync();
            if (user?.InstitucionId is null)
            {
                return Forbid();
            }

            var result = await _workflowService.UnlinkReportAsync(id, reportId, ActorOf(user));
            return Finish(result, "Reporte quitado del incidente.", id);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangeStatus(int id, string newStatus, string? message)
        {
            var user = await _accountService.GetCurrentUserAsync();
            if (user?.InstitucionId is null)
            {
                return Forbid();
            }

            var result = await _workflowService.ChangeStatusAsync(
                id, new ChangeIncidentStatusDto { NewStatus = newStatus, Message = message }, ActorOf(user));

            return Finish(result, "Estado del incidente actualizado.", id);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AcceptSuggestion(int reportId)
        {
            var user = await _accountService.GetCurrentUserAsync();
            if (user?.InstitucionId is null)
            {
                return Forbid();
            }

            var result = await _workflowService.AcceptSuggestionAsync(reportId, ActorOf(user));
            return FinishForReport(result, "Reporte vinculado al incidente sugerido.", reportId);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> IgnoreSuggestion(int reportId)
        {
            var user = await _accountService.GetCurrentUserAsync();
            if (user?.InstitucionId is null)
            {
                return Forbid();
            }

            var result = await _workflowService.IgnoreSuggestionAsync(reportId, ActorOf(user));
            return FinishForReport(result, "Sugerencia ignorada.", reportId);
        }

        private ReportActorDto ActorOf(UserDto user) =>
            new(user.Id, user.InstitucionId!.Value, HttpContext.Connection.RemoteIpAddress?.ToString());

        private async Task LoadSelectionAsync(SaveIncidentViewModel model, int institutionId)
        {
            var rows = await _queryService.GetReportsForSelectionAsync(model.ReportIds, institutionId);
            ViewData["SelectedReports"] = rows;
            model.ReportIds = rows.Select(r => r.Id).ToList();   // descarta ids ajenos o inexistentes
        }

        private IActionResult Finish(IncidentWorkflowResult result, string successMessage, int incidentId)
        {
            if (result.NotFound)
            {
                TempData["Error"] = result.Error;
                return RedirectToAction(nameof(Index));
            }

            TempData[result.Success ? "Success" : "Error"] = result.Success ? successMessage : result.Error;
            return RedirectToAction(nameof(Details), new { id = incidentId });
        }

        private IActionResult FinishForReport(IncidentWorkflowResult result, string successMessage, int reportId)
        {
            if (result.NotFound)
            {
                TempData["Error"] = "El reporte no existe.";
                return RedirectToAction("Index", "Reports");
            }

            TempData[result.Success ? "Success" : "Error"] = result.Success ? successMessage : result.Error;
            return RedirectToAction("Details", "Reports", new { id = reportId });
        }
    }
}
