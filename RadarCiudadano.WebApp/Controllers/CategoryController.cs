using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using RadarCiudadano.Core.Application.DTOs.Category;
using RadarCiudadano.Core.Application.Interfaces;
using RadarCiudadano.Core.Application.ViewModels.Category;
using System.Runtime.CompilerServices;
using System.Security.Cryptography.X509Certificates;

namespace RadarCiudadano.WebApp.Controllers
{
    public class CategoryController : Controller
    {
        private readonly IAccountServiceForWebApp _accountService;
        private readonly IMapper _mapper;
        private readonly ICategoryService _categoryService;

        public CategoryController(IAccountServiceForWebApp account, IMapper mapper, ICategoryService category)
        {
            _accountService = account;
            _mapper = mapper;
            _categoryService = category;
        }
        
        [HttpGet]
        [Authorize(Roles = "Administrator")]
        public async Task<IActionResult> Index(string serchTerm)
        {

           var currentUser = await _accountService.GetCurrentUserAsync();


            if (!currentUser.InstitucionId.HasValue)
            {
                return Forbid();
            }

            var categories = await _categoryService.GetAllByInstitution(currentUser.InstitucionId, serchTerm);

            var categoriesVM = _mapper.Map<CategoryViewModel>(categories);
            
            return View(categoriesVM);
        }



        [HttpGet]
        [Authorize(Roles = "Administrator")]
        public async Task<IActionResult> Create()
        {
            var currentUser = await _accountService.GetCurrentUserAsync();

            if (!currentUser.InstitucionId.HasValue)
            {
                return Forbid();
            }

            var category = new CategoryViewModel
            {
                Id = 0,
                Name = "",
                Description = "",
                InstitutionId = currentUser.InstitucionId ?? 0,
                IsActive = true,
            };

            return View(category);
        }

        [HttpPost]
        [Authorize(Roles = "Administrator")]
        public async Task<IActionResult> Create(CategoryViewModel model)
        {

            var currentUser = await _accountService.GetCurrentUserAsync();

            if (!ModelState.IsValid)
            {
                TempData["Error"] = "Por favor, corrija los errores en el formulario.";
                return View(model);
            }

            if (!currentUser.InstitucionId.HasValue)
            {
                return Forbid();
            }

            var categoryDto = _mapper.Map<CategoryDto>(model);

            var result = await _categoryService.SaveDtoAsync(categoryDto);

            if(result == null)
            {
                TempData["Error"] = "Ocurrió un error al guardar la categoría.";
                return View(model);
            }

            TempData["Success"] = "Categoría creada exitosamente.";

            return RedirectToAction(nameof(Index));
        }

        // POST: CategoryController/Create
        [HttpGet]
        [Authorize(Roles = "Administrator")]
        public async Task<IActionResult> Edit(int id)
        {
            try
            {
                var categoryDto = await _categoryService.GetDtoById(id);

                if (categoryDto == null)
                {
                    return NotFound();
                }
                var categoryViewModel = _mapper.Map<CategoryViewModel>(categoryDto);
                return View(categoryViewModel);
            }
            catch
            {
                TempData["Error"] = "Ocurrió un error inesperado al cargar la categoría, por favor, comuníquese con el administrador. b ml";
                return RedirectToAction(nameof(Index));
            }
        }

        [HttpPost]
        [Authorize(Roles = "Administrator")]
        public async Task<IActionResult> Edit(int id, CategoryViewModel model)
        {
            if (!ModelState.IsValid)
            {
                TempData["Error"] = "Por favor, corrija los errores en el formulario.";
                return View(model);
            }

            var categoryDto = _mapper.Map<CategoryDto>(model);

            var result = await _categoryService.UpdateDtoAsync(categoryDto, id);

            if (result == null)
            {
                TempData["Error"] = "Ocurrió un error al guardar la categoría.";
                return View(model);
            }

            TempData["Success"] = "Categoría actualizada exitosamente.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [Authorize(Roles = "Administrator")]
        public async Task<IActionResult>ToggleActive(int id)
        {
            var categoryDto = await _categoryService.GetDtoById(id);

            if (categoryDto == null)
            {
                TempData["Error"] = "La categoría no existe.";
                return RedirectToAction(nameof(Index));
            }

            var currentUser = await _accountService.GetCurrentUserAsync();

            if (!currentUser.InstitucionId.HasValue)
            {
                TempData["Error"] = "No tiene permisos para realizar esta acción.";
                return RedirectToAction(nameof(Index));
            }

            var result = await _categoryService.ToggleActive(id, currentUser.InstitucionId.Value);

            if (!result)
            {
                TempData["Error"] = "Ocurrió un error al actualizar la categoría.";
                return RedirectToAction(nameof(Index));
            }

            TempData["Success"] = "Categoría actualizada exitosamente.";

            return RedirectToAction(nameof(Index));

        }
    }
}
