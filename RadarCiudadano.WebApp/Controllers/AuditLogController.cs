using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using RadarCiudadano.Core.Application.DTOs.AuditLog;
using RadarCiudadano.Core.Application.DTOs.User;
using RadarCiudadano.Core.Application.Helpers;
using RadarCiudadano.Core.Application.Interfaces;
using RadarCiudadano.Core.Application.ViewModels.AuditLog;
using RadarCiudadano.Core.Domain.Common;

namespace RadarCiudadano.WebApp.Controllers
{
    // Solo lectura: el registro de auditoría no se crea, edita ni borra desde la pantalla.
    [Authorize(Roles = "Administrator")]
    public class AuditLogController : Controller
    {
        private const int PageSize = 20;

        private readonly IAccountServiceForWebApp _accountService;
        private readonly IAuditLogService _auditLogService;
        private readonly IMapper _mapper;

        public AuditLogController(IAccountServiceForWebApp account, IAuditLogService auditLogService, IMapper mapper)
        {
            _accountService = account;
            _auditLogService = auditLogService;
            _mapper = mapper;
        }

        [HttpGet]
        public async Task<IActionResult> Index(AuditLogFilterViewModel filter, int page = 1)
        {
            var currentUser = await _accountService.GetCurrentUserAsync();
            if (currentUser?.InstitucionId is null)
            {
                return Forbid();
            }

            var institutionId = currentUser.InstitucionId.Value;
            page = Math.Max(page, 1);

            // Usuarios de la institución: llenan el filtro y permiten mostrar nombres en vez de ids.
            var users = await _accountService.GetUsersFiltered(new UserFilterDto { InstitucionId = institutionId }, 1, 1000);
            var names = users.Items.ToDictionary(u => u.Id, u => $"{u.Name} {u.LastName}".Trim());

            ViewData["Users"] = users.Items
                .OrderBy(u => u.Name)
                .Select(u => new SelectListItem($"{u.Name} {u.LastName}".Trim(), u.Id))
                .ToList();

            ViewData["Actions"] = (await _auditLogService.GetActionTypesAsync(institutionId))
                .Select(a => new SelectListItem(a, a))
                .ToList();

            var invalidRange = filter.From.HasValue && filter.To.HasValue && filter.From > filter.To;

            if (!ModelState.IsValid || invalidRange)
            {
                ModelState.AddModelError(string.Empty, invalidRange
                    ? "La fecha inicial no puede ser posterior a la final."
                    : "Las fechas del filtro no son válidas.");

                return View(BuildViewModel(filter, [], 0, page));
            }

            var result = await _auditLogService.GetPagedAsync(new AuditLogFilterDto
            {
                InstitutionId = institutionId,   // RN-07: el Administrador solo ve su institución
                UserId = filter.UserId,
                Action = filter.ActionType,
                FromUtc = filter.From.HasValue ? DominicanTime.StartOfDayUtc(filter.From.Value) : null,
                ToUtcExclusive = filter.To.HasValue ? DominicanTime.StartOfDayUtc(filter.To.Value.AddDays(1)) : null
            }, page, PageSize);

            var rows = _mapper.Map<List<AuditLogViewModel>>(result.Items);

            foreach (var row in rows)
            {
                row.UserName = ResolveUserName(row.UserId, names);
            }

            return View(BuildViewModel(filter, rows, result.TotalCount, result.Page));
        }

        private static string ResolveUserName(string? userId, Dictionary<string, string> names)
        {
            if (string.IsNullOrEmpty(userId))
            {
                return "Sistema";
            }

            return names.TryGetValue(userId, out var name) ? name : "Usuario no disponible";
        }

        private static AuditLogIndexViewModel BuildViewModel(AuditLogFilterViewModel filter, List<AuditLogViewModel> rows, int total, int page) =>
            new()
            {
                Filter = filter,
                Logs = new PageResult<AuditLogViewModel>
                {
                    Items = rows,
                    TotalCount = total,
                    Page = page,
                    PageSize = PageSize
                }
            };
    }
}