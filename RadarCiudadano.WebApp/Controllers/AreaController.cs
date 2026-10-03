using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using RadarCiudadano.Core.Application.DTOs.Area;
using RadarCiudadano.Core.Application.Interfaces;
using RadarCiudadano.Core.Application.ViewModels.Area;

namespace RadarCiudadano.WebApp.Controllers
{
    public class AreaController : Controller
    {
        private readonly IAccountServiceForWebApp _accountService;
        private readonly IMapper _mapper;
        private readonly IAreaService _areaService;

        public AreaController(IAccountServiceForWebApp account, IMapper mapper, IAreaService area)
        {
            _accountService = account;
            _mapper = mapper;
            _areaService = area;
        }

        // Institución del usuario en sesión (RN-07). Null si no tiene.
        private async Task<int?> GetInstitutionIdAsync()
        {
            var user = await _accountService.GetCurrentUserAsync();
            return user?.InstitucionId;
        }

        [HttpGet]
        [Authorize(Roles = "Administrator")]
        public async Task<IActionResult> Index(string? searchTerm)
        {
            var institutionId = await GetInstitutionIdAsync();
            if (institutionId is null)
            {
                return Forbid();
            }

            var areas = await _areaService.GetAllByInstitution(institutionId.Value, searchTerm);

            return View(_mapper.Map<List<AreaViewModel>>(areas));
        }

        [HttpGet]
        [Authorize(Roles = "Administrator")]
        public async Task<IActionResult> Create()
        {
            var institutionId = await GetInstitutionIdAsync();
            if (institutionId is null)
            {
                return Forbid();
            }

            return View(new AreaViewModel
            {
                InstitutionId = institutionId.Value,
                IsActive = true
            });
        }

        [HttpPost]
        [Authorize(Roles = "Administrator")]
        public async Task<IActionResult> Create(AreaViewModel model)
        {
            var institutionId = await GetInstitutionIdAsync();
            if (institutionId is null)
            {
                return Forbid();
            }

            if (!ModelState.IsValid)
            {
                TempData["Error"] = "Por favor, corrija los errores en el formulario.";
                return View(model);
            }

            // Nunca se confía en el InstitutionId del formulario.
            model.InstitutionId = institutionId.Value;
            model.Name = model.Name.Trim();

            var existing = await _areaService.GetAllByInstitution(institutionId.Value);
            if (existing.Any(a => a.Name.Equals(model.Name, StringComparison.OrdinalIgnoreCase)))
            {
                ModelState.AddModelError(nameof(model.Name), "Ya existe un área con ese nombre.");
                return View(model);
            }

            var result = await _areaService.SaveDtoAsync(_mapper.Map<AreaDto>(model));

            if (result == null)
            {
                TempData["Error"] = "Ocurrió un error al guardar el área.";
                return View(model);
            }

            TempData["Success"] = "Área creada exitosamente.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        [Authorize(Roles = "Administrator")]
        public async Task<IActionResult> Edit(int id)
        {
            var institutionId = await GetInstitutionIdAsync();
            if (institutionId is null)
            {
                return Forbid();
            }

            var areaDto = await _areaService.GetDtoById(id);

            // Un área de otra institución se trata como inexistente (RN-07).
            if (areaDto == null || areaDto.InstitutionId != institutionId)
            {
                TempData["Error"] = "El área no existe.";
                return RedirectToAction(nameof(Index));
            }

            return View(_mapper.Map<AreaViewModel>(areaDto));
        }

        [HttpPost]
        [Authorize(Roles = "Administrator")]
        public async Task<IActionResult> Edit(int id, AreaViewModel model)
        {
            var institutionId = await GetInstitutionIdAsync();
            if (institutionId is null)
            {
                return Forbid();
            }

            if (!ModelState.IsValid)
            {
                TempData["Error"] = "Por favor, corrija los errores en el formulario.";
                return View(model);
            }

            var current = await _areaService.GetDtoById(id);
            if (current == null || current.InstitutionId != institutionId)
            {
                TempData["Error"] = "El área no existe.";
                return RedirectToAction(nameof(Index));
            }

            model.Name = model.Name.Trim();

            var existing = await _areaService.GetAllByInstitution(institutionId.Value);
            if (existing.Any(a => a.Id != id && a.Name.Equals(model.Name, StringComparison.OrdinalIgnoreCase)))
            {
                ModelState.AddModelError(nameof(model.Name), "Ya existe un área con ese nombre.");
                return View(model);
            }

            // Institución y estado no se editan aquí: el estado se cambia con ToggleActive.
            model.Id = id;
            model.InstitutionId = institutionId.Value;
            model.IsActive = current.IsActive;

            var result = await _areaService.UpdateDtoAsync(_mapper.Map<AreaDto>(model), id);

            if (result == null)
            {
                TempData["Error"] = "Ocurrió un error al guardar el área.";
                return View(model);
            }

            TempData["Success"] = "Área actualizada exitosamente.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [Authorize(Roles = "Administrator")]
        public async Task<IActionResult> ToggleActive(int id)
        {
            var institutionId = await GetInstitutionIdAsync();
            if (institutionId is null)
            {
                return Forbid();
            }

            // El servicio devuelve false si no existe o es de otra institución.
            var result = await _areaService.ToggleActive(id, institutionId.Value);

            if (!result)
            {
                TempData["Error"] = "No se pudo actualizar el área.";
                return RedirectToAction(nameof(Index));
            }

            TempData["Success"] = "Estado del área actualizado.";
            return RedirectToAction(nameof(Index));
        }
    }
}
