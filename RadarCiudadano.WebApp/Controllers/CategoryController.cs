using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RadarCiudadano.Core.Application.DTOs.Category;
using RadarCiudadano.Core.Application.Interfaces;
using RadarCiudadano.Core.Application.ViewModels.Category;

namespace RadarCiudadano.WebApp.Controllers
{
    public class CategoryController : Controller
    {
        private readonly IAccountServiceForWebApp _accountService;
        private readonly IMapper _mapper;
        private readonly ICategoryService _categoryService;
        private readonly IAuditLogService _audit;

        public CategoryController(IAccountServiceForWebApp account, IMapper mapper, ICategoryService category, IAuditLogService audit)
        {
            _accountService = account;
            _mapper = mapper;
            _categoryService = category;
            _audit = audit;
        }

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

            var categories = await _categoryService.GetAllByInstitution(institutionId.Value, searchTerm);

            ViewData["NoActiveCategories"] = !await _categoryService.HasActiveCategories(institutionId.Value);

            return View(_mapper.Map<List<CategoryViewModel>>(categories));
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

            return View(new CategoryViewModel
            {
                Id = 0,
                InstitutionId = institutionId.Value,
                IsActive = true
            });
        }

        [HttpPost]
        [Authorize(Roles = "Administrator")]
        public async Task<IActionResult> Create(CategoryViewModel model)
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

            var existing = await _categoryService.GetAllByInstitution(institutionId.Value);
            if (existing.Any(c => c.Name.Equals(model.Name, StringComparison.OrdinalIgnoreCase)))
            {
                ModelState.AddModelError(nameof(model.Name), "Ya existe una categoría con ese nombre.");
                return View(model);
            }

            var result = await _categoryService.SaveDtoAsync(_mapper.Map<CategoryDto>(model));

            if (result == null)
            {
                TempData["Error"] = "Ocurrió un error al guardar la categoría.";
                return View(model);
            }

            TempData["Success"] = "Categoría creada exitosamente.";
            await _audit.LogAsync("Creación de categoría", "Category", result.Id.ToString(), $"Nombre: {result.Name}");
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

            var categoryDto = await _categoryService.GetDtoById(id);

            // Una categoría de otra institución se trata como inexistente (RN-07).
            if (categoryDto == null || categoryDto.InstitutionId != institutionId)
            {
                TempData["Error"] = "La categoría no existe.";
                return RedirectToAction(nameof(Index));
            }

            return View(_mapper.Map<CategoryViewModel>(categoryDto));
        }

        [HttpPost]
        [Authorize(Roles = "Administrator")]
        public async Task<IActionResult> Edit(int id, CategoryViewModel model)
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

            var current = await _categoryService.GetDtoById(id);
            if (current == null || current.InstitutionId != institutionId)
            {
                TempData["Error"] = "La categoría no existe.";
                return RedirectToAction(nameof(Index));
            }

            model.Name = model.Name.Trim();

            var existing = await _categoryService.GetAllByInstitution(institutionId.Value);
            if (existing.Any(c => c.Id != id && c.Name.Equals(model.Name, StringComparison.OrdinalIgnoreCase)))
            {
                ModelState.AddModelError(nameof(model.Name), "Ya existe una categoría con ese nombre.");
                return View(model);
            }

            // Institución y estado no se editan aquí: el estado se cambia con ToggleActive.
            model.Id = id;
            model.InstitutionId = institutionId.Value;
            model.IsActive = current.IsActive;

            var result = await _categoryService.UpdateDtoAsync(_mapper.Map<CategoryDto>(model), id);

            if (result == null)
            {
                TempData["Error"] = "Ocurrió un error al guardar la categoría.";
                return View(model);
            }
            await _audit.LogAsync("Edición de categoría", "Category", result.Id.ToString(), $"Nombre: {result.Name}");
            TempData["Success"] = "Categoría actualizada exitosamente.";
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
            var result = await _categoryService.ToggleActive(id, institutionId.Value);

            if (result == null)
            {
                TempData["Error"] = "No se pudo actualizar la categoría.";
                return RedirectToAction(nameof(Index));
            }

            await _audit.LogAsync("Actualización de estado de categoría", "Category", result.Id.ToString(), $"Nombre: {result.Name}");

            TempData["Success"] = "Estado de la categoría actualizado.";
            return RedirectToAction(nameof(Index));
        }
    }
}