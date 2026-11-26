using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using RadarCiudadano.Core.Application.DTOs.Report;
using RadarCiudadano.Core.Application.DTOs.User;
using RadarCiudadano.Core.Application.Helpers;
using RadarCiudadano.Core.Application.Interfaces;
using RadarCiudadano.Core.Application.ViewModels.Report;
using RadarCiudadano.Core.Domain.Common;

namespace RadarCiudadano.WebApp.Controllers
{
    // RN-08: el MAP no entra aquí; solo ve datos agregados.
    [Authorize(Roles = "Administrator,Manager")]
    public class ReportsController : Controller
    {
        private const int PageSize = 20;

        private readonly IAccountServiceForWebApp _accountService;
        private readonly IReportQueryService _queryService;
        private readonly ICategoryService _categoryService;
        private readonly IAreaService _areaService;
        private readonly IReportWorkflowService _workflowService;



        public ReportsController(
            IAccountServiceForWebApp accountService,
            IReportQueryService queryService,
            ICategoryService categoryService,
            IAreaService areaService,
            IReportWorkflowService workflowService)
        {
            _accountService = accountService;
            _queryService = queryService;
            _categoryService = categoryService;
            _areaService = areaService;
            _workflowService = workflowService;
        }

        [HttpGet]
        public async Task<IActionResult> Index(ReportFilterViewModel filter, int page = 1)
        {
            var currentUser = await _accountService.GetCurrentUserAsync();
            if (currentUser?.InstitucionId is null)
            {
                return Forbid();
            }

            var institutionId = currentUser.InstitucionId.Value;
            page = Math.Max(page, 1);

            await LoadFilterListsAsync(institutionId);

            var invalidRange = filter.From.HasValue && filter.To.HasValue && filter.From > filter.To;

            if (!ModelState.IsValid || invalidRange)
            {
                ModelState.AddModelError(string.Empty, invalidRange
                    ? "La fecha inicial no puede ser posterior a la final."
                    : "Los filtros no son válidos.");

                return View(BuildViewModel(filter, [], 0, page));
            }

            var result = await _queryService.GetPagedAsync(new ReportFilterDto
            {
                InstitutionId = institutionId,   // RN-07: nunca se toma del formulario
                AreaId = filter.AreaId,
                CategoryId = filter.CategoryId,
                Priority = filter.Priority,
                Sentiment = filter.Sentiment,
                Status = filter.Status,
                SourceChannel = filter.SourceChannel,
                FromUtc = filter.From.HasValue ? DominicanTime.StartOfDayUtc(filter.From.Value) : null,
                ToUtcExclusive = filter.To.HasValue ? DominicanTime.StartOfDayUtc(filter.To.Value.AddDays(1)) : null,
                SearchTerm = filter.SearchTerm
            }, page, PageSize);

            return View(BuildViewModel(filter, result.Items, result.TotalCount, result.Page));
        }
        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var currentUser = await _accountService.GetCurrentUserAsync();
            if (currentUser?.InstitucionId is null)
            {
                return Forbid();
            }

            var institutionId = currentUser.InstitucionId.Value;

            var detail = await _queryService.GetDetailAsync(id, institutionId);
            if (detail is null)
            {
                TempData["Error"] = "El reporte no existe.";
                return RedirectToAction(nameof(Index));
            }

            ViewData["AssignAreas"] = (await _areaService.GetAllByInstitution(institutionId))
                .Where(a => a.IsActive)
                .Select(a => new SelectListItem(a.Name, a.Id.ToString()))
                .ToList();

            ViewData["AiCategories"] = (await _categoryService.GetAllByInstitution(institutionId))
                .Where(c => c.IsActive || c.Id == detail.CategoryId)
                .OrderBy(c => c.Name)
                .Select(c => new SelectListItem(c.IsActive ? c.Name : $"{c.Name} (inactiva)", c.Id.ToString()))
                .ToList();

            // Gestores y administradores activos de la institución (el MAP no tiene institución).
            var users = await _accountService.GetUsersFiltered(new UserFilterDto { InstitucionId = institutionId, Status = true }, 1, 1000);
            ViewData["Assignees"] = users.Items
                .OrderBy(u => u.Name)
                .Select(u => new SelectListItem($"{u.Name} {u.LastName}".Trim(), u.Id))
                .ToList();

            return View(detail);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Assign(int id, int? areaId, string? assignedUserId)
        {
            var currentUser = await _accountService.GetCurrentUserAsync();
            if (currentUser?.InstitucionId is null)
            {
                return Forbid();
            }

            if (areaId is null)
            {
                TempData["Error"] = "Selecciona un área.";
                return RedirectToAction(nameof(Details), new { id });
            }

            var result = await _workflowService.AssignAsync(
                id,
                new AssignReportDto
                {
                    AreaId = areaId.Value,
                    AssignedUserId = assignedUserId,
                    DetailUrl = Url.Action(nameof(Details), "Reports", new { id }, Request.Scheme)!
                },
                new ReportActorDto(currentUser.Id, currentUser.InstitucionId.Value, HttpContext.Connection.RemoteIpAddress?.ToString()));

            if (result.NotFound)
            {
                TempData["Error"] = result.Error;
                return RedirectToAction(nameof(Index));
            }

            if (result.Success)
            {
                TempData["Success"] = "Asignación guardada.";
            }
            else
            {
                TempData["Error"] = result.Error;
            }

            return RedirectToAction(nameof(Details), new { id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangeStatus(int id, string newStatus, string? observation)
        {
            var currentUser = await _accountService.GetCurrentUserAsync();
            if (currentUser?.InstitucionId is null)
            {
                return Forbid();
            }

            var result = await _workflowService.ChangeStatusAsync(
                id,
                new ChangeReportStatusDto { NewStatus = newStatus, Observation = observation },
                new ReportActorDto(currentUser.Id, currentUser.InstitucionId.Value, HttpContext.Connection.RemoteIpAddress?.ToString()));

            if (result.NotFound)
            {
                TempData["Error"] = result.Error;
                return RedirectToAction(nameof(Index));
            }

            if (result.Success)
            {
                TempData["Success"] = "Estado del reporte actualizado.";
            }
            else
            {
                TempData["Error"] = result.Error;
            }

            return RedirectToAction(nameof(Details), new { id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddResponse(int id, string? message, bool sendEmail)
        {
            var currentUser = await _accountService.GetCurrentUserAsync();
            if (currentUser?.InstitucionId is null)
            {
                return Forbid();
            }

            var result = await _workflowService.AddResponseAsync(
                id, new AddReportResponseDto { Message = message, SendEmail = sendEmail }, ActorOf(currentUser));

            return Finish(result, id, "Respuesta registrada.");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateAiMetadata(int id, int? categoryId, string? priority)
        {
            var currentUser = await _accountService.GetCurrentUserAsync();
            if (currentUser?.InstitucionId is null)
            {
                return Forbid();
            }

            var result = await _workflowService.UpdateAiMetadataAsync(
                id, new UpdateAiMetadataDto { CategoryId = categoryId, Priority = priority }, ActorOf(currentUser));

            return Finish(result, id, "Clasificación actualizada.");
        }

        // Se suma al [Authorize] de la clase: solo el Administrador institucional llega aquí.
        [HttpPost]
        [Authorize(Roles = "Administrator")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var currentUser = await _accountService.GetCurrentUserAsync();
            if (currentUser?.InstitucionId is null)
            {
                return Forbid();
            }

            var result = await _workflowService.DeleteAsync(id, ActorOf(currentUser));

            if (result.Success)
            {
                TempData["Success"] = "Reporte eliminado.";
                return RedirectToAction(nameof(Index));
            }

            return Finish(result, id, string.Empty);
        }

        private ReportActorDto ActorOf(UserDto user) =>
            new(user.Id, user.InstitucionId!.Value, HttpContext.Connection.RemoteIpAddress?.ToString());

        private IActionResult Finish(ReportWorkflowResult result, int id, string successMessage)
        {
            if (result.NotFound)
            {
                TempData["Error"] = result.Error;
                return RedirectToAction(nameof(Index));
            }

            if (result.Success)
            {
                TempData["Success"] = successMessage;
            }
            else
            {
                TempData["Error"] = result.Error;
            }

            return RedirectToAction(nameof(Details), new { id });
        }

        private async Task LoadFilterListsAsync(int institutionId)
        {
            // Se incluyen las inactivas: reportes viejos pueden tener una categoría o área ya desactivada.
            ViewData["Areas"] = (await _areaService.GetAllByInstitution(institutionId))
                .Select(a => new SelectListItem(a.Name, a.Id.ToString()))
                .ToList();

            ViewData["Categories"] = (await _categoryService.GetAllByInstitution(institutionId))
                .Select(c => new SelectListItem(c.Name, c.Id.ToString()))
                .ToList();
        }

        private static ReportIndexViewModel BuildViewModel(ReportFilterViewModel filter, List<ReportListItemDto> items, int total, int page) =>
            new()
            {
                Filter = filter,
                Reports = new PageResult<ReportListItemDto>
                {
                    Items = items,
                    TotalCount = total,
                    Page = page,
                    PageSize = PageSize
                }
            };
    }
}