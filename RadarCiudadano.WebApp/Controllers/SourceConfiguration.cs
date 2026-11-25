using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using RadarCiudadano.Core.Application.DTOs.SourceConfiguration;
using RadarCiudadano.Core.Application.Interfaces;
using RadarCiudadano.Core.Application.ViewModels.SourceConfiguration;

namespace RadarCiudadano.WebApp.Controllers
{
    [Authorize(Roles = "Administrator,Map")]
    public class SourceConfigurationController : Controller
    {
        private readonly IAccountServiceForWebApp _accountService;
        private readonly IMapper _mapper;
        private readonly ISourceConfigurationService _sourceService;
        private readonly ISourceTypeCatalog _catalog;
        private readonly IInstitutionService _institutionService;
        private readonly IAuditLogService _audit;

        public SourceConfigurationController(
            IAccountServiceForWebApp account,
            IMapper mapper,
            ISourceConfigurationService sourceService,
            ISourceTypeCatalog catalog,
            IInstitutionService institutionService,
            IAuditLogService audit)
        {
            _accountService = account;
            _mapper = mapper;
            _sourceService = sourceService;
            _catalog = catalog;
            _institutionService = institutionService;
            _audit = audit;
        }

       

        [HttpGet]
        public async Task<IActionResult> Index(string? searchTerm, string? sourceType, int? institutionId)
        {
            var (ok, scope) = await GetScopeAsync();
            if (!ok)
            {
                return Forbid();
            }

            // El MAP puede filtrar por institución; el Administrador siempre queda limitado a la suya.
            var sources = await _sourceService.GetFiltered(IsMap ? institutionId : scope, searchTerm, sourceType);

            await LoadInstitutionsAsync(onlyActive: false);

            return View(_mapper.Map<List<SourceConfigurationViewModel>>(sources));
        }

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            var (ok, _) = await GetScopeAsync();
            if (!ok)
            {
                return Forbid();
            }

            await LoadInstitutionsAsync(onlyActive: true);

            return View(new SaveSourceConfigurationViewModel { SourceType = _catalog.All[0].Type });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(SaveSourceConfigurationViewModel model)
        {
            var (ok, scope) = await GetScopeAsync();
            if (!ok)
            {
                return Forbid();
            }

            // Administrador: siempre su institución. MAP: la que eligió (el servicio valida que exista y esté activa).
            model.InstitutionId = scope ?? model.InstitutionId;

            if (ModelState.IsValid)
            {
                var result = await _sourceService.CreateAsync(_mapper.Map<SaveSourceConfigurationDto>(model));

                if (result.Success)
                {
                    TempData["Success"] = "Fuente creada exitosamente.";
                    await _audit.LogAsync("Creación de fuente", "SourceConfiguration", result.Id?.ToString(), $"Nombre de fuente: {model.Name}");
                    return RedirectToAction(nameof(Index));
                }

                AddErrors(result.Errors);
            }

            TempData["Error"] = "Por favor, corrija los errores en el formulario.";
            await LoadInstitutionsAsync(onlyActive: true);
            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var (ok, scope) = await GetScopeAsync();
            if (!ok)
            {
                return Forbid();
            }

            var source = await _sourceService.GetForEditAsync(id, scope);

            if (source is null)
            {
                TempData["Error"] = "La fuente no existe.";
                return RedirectToAction(nameof(Index));
            }

            await LoadInstitutionsAsync(onlyActive: false);
            return View(_mapper.Map<SaveSourceConfigurationViewModel>(source));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, SaveSourceConfigurationViewModel model)
        {
            var (ok, scope) = await GetScopeAsync();
            if (!ok)
            {
                return Forbid();
            }

            model.Id = id;

            if (ModelState.IsValid)
            {
                var result = await _sourceService.UpdateAsync(_mapper.Map<SaveSourceConfigurationDto>(model), scope);

                if (result.NotFound)
                {
                    TempData["Error"] = "La fuente no existe.";
                    return RedirectToAction(nameof(Index));
                }

                if (result.Success)
                {
                    await _audit.LogAsync("Actualización de fuente", "SourceConfiguration", result.Id?.ToString(), $"Nombre de fuente: {model.Name}");
                    TempData["Success"] = "Fuente actualizada exitosamente.";
                    return RedirectToAction(nameof(Index));
                }

                AddErrors(result.Errors);
            }

            TempData["Error"] = "Por favor, corrija los errores en el formulario.";
            await LoadInstitutionsAsync(onlyActive: false);
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleActive(int id)
        {
            var (ok, scope) = await GetScopeAsync();
            if (!ok)
            {
                return Forbid();
            }

            // El servicio devuelve null si no existe o es de otra institución.
            var result = await _sourceService.ToggleActive(id, scope);

            if (result == null)
            {
                TempData["Error"] = "No se pudo actualizar la fuente.";
                return RedirectToAction(nameof(Index));
            }
            await _audit.LogAsync("Actualización de estado de fuente", "SourceConfiguration", result.Id.ToString(), $"Nombre de fuente: {result.Name}");
            TempData["Success"] = "Estado de la fuente actualizado.";
            return RedirectToAction(nameof(Index));
        }

        // Prueba las credenciales del formulario sin guardar nada.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> TestConnection(SaveSourceConfigurationViewModel model)
        {
            var (ok, scope) = await GetScopeAsync();
            if (!ok)
            {
                return Json(new { ok = false, message = "No tienes permisos para esta acción." });
            }

            var result = await _sourceService.TestConnectionAsync(_mapper.Map<SaveSourceConfigurationDto>(model), scope);

            return Json(new { ok = result.Success, message = result.Message });
        }

        private bool IsMap => User.IsInRole("Map");

        // Scope: institución a la que se limita la operación. MAP = null (sin restricción).
        // Ok es false si es un Administrador sin institución asignada.
        private async Task<(bool Ok, int? Scope)> GetScopeAsync()
        {
            if (IsMap)
            {
                return (true, null);
            }

            var user = await _accountService.GetCurrentUserAsync();
            return (user?.InstitucionId is not null, user?.InstitucionId);
        }

        // Solo el MAP necesita el select de instituciones.
        private async Task LoadInstitutionsAsync(bool onlyActive)
        {
            if (!IsMap)
            {
                return;
            }

            var institutions = await _institutionService.GetAllListDto();

            ViewData["Institutions"] = institutions
                .Where(i => !onlyActive || i.IsActive)
                .OrderBy(i => i.Name)
                .Select(i => new SelectListItem(i.Name, i.Id.ToString()))
                .ToList();
        }

        private void AddErrors(IEnumerable<FieldErrorDto> errors)
        {
            foreach (var error in errors)
            {
                var key = error.IsParameter ? $"Values[{error.Key}]" : error.Key;
                ModelState.AddModelError(key, error.Message);
            }
        }
    }
}