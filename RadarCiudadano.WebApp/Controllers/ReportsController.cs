using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using RadarCiudadano.Core.Application.DTOs.Report;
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

        public ReportsController(
            IAccountServiceForWebApp accountService,
            IReportQueryService queryService,
            ICategoryService categoryService,
            IAreaService areaService)
        {
            _accountService = accountService;
            _queryService = queryService;
            _categoryService = categoryService;
            _areaService = areaService;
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

            var detail = await _queryService.GetDetailAsync(id, currentUser.InstitucionId.Value);
            if (detail is null)
            {
                TempData["Error"] = "El reporte no existe.";
                return RedirectToAction(nameof(Index));
            }

            return View(detail);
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