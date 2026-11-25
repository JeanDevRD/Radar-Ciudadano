using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RadarCiudadano.Core.Application.DTOs.Institution;
using RadarCiudadano.Core.Application.Interfaces;
using RadarCiudadano.Core.Application.ViewModels.Institution;
using RadarCiudadano.WebApp.Helpers;

namespace RadarCiudadano.WebApp.Controllers
{
    public class InstitutionController : Controller
    {
        private readonly IMapper _mapper;
        private readonly IInstitutionService _institutionService;
        public InstitutionController(IMapper mapper, IInstitutionService institutionService)
        {
            _mapper = mapper;
            _institutionService = institutionService;
        }

        [HttpGet]
        [Authorize(Roles = "Administrator,Map")]
        public async Task<IActionResult> Index(string? searchTerm)
        {

            var institutions = await _institutionService.GetAllListDto();

            var institutionsVM = _mapper.Map<List<InstitutionViewModel>>(institutions);

            if (!string.IsNullOrEmpty(searchTerm))
            {
                institutionsVM = institutionsVM
                    .Where(i => i.Name.Contains(searchTerm, StringComparison.OrdinalIgnoreCase) ||
                                (i.Acronym != null && i.Acronym.Contains(searchTerm, StringComparison.OrdinalIgnoreCase))).ToList();
            }

            return View(institutionsVM);
        }
        
        [HttpGet]
        [Authorize(Roles = "Map")]
        public async Task<IActionResult> Create()
        {
            var model = new InstitutionViewModel
            {
                IsActive = true,
                RegistrationDate = DateTime.UtcNow
            };
            return View(model);
        }

        
        [HttpPost]
        [Authorize(Roles = "Map")]
        public async Task<IActionResult> Create(InstitutionViewModel model)
        {
            
            if (!ModelState.IsValid)
            {
                TempData["ErrorMessage"] = "Por favor, corrija los errores en el formulario.";
                return View(model);
            }
                
            var institutionDto = _mapper.Map<InstitutionDto>(model);

            institutionDto.RegistrationDate = DateTime.UtcNow;

            var tempId = Guid.NewGuid().ToString();

            if (model.LogoFile != null)
            {
                var extension = Path.GetExtension(model.LogoFile.FileName).ToLowerInvariant();
                var validExtensions = new[] { ".jpg", ".jpeg", ".png" };

                if (!validExtensions.Contains(extension))
                {
                    ModelState.AddModelError(nameof(model.LogoFile), "Solo se permiten imágenes JPG o PNG.");
                    return View(model);
                }

                if (model.LogoFile.Length > 5_242_880)
                {
                    ModelState.AddModelError(nameof(model.LogoFile), "La foto no puede pasar de 5 MB.");
                    return View(model);
                }

                
                var photoPath = UploadFile.Uploader(model.LogoFile, tempId, "Institutions");
                institutionDto.LogoUrl = photoPath;

            }

            var institutions = await _institutionService.GetAllListDto();

            if (institutions.Any(i => i.Name.Equals(institutionDto.Name, StringComparison.OrdinalIgnoreCase)))
            {
                TempData["ErrorMessage"] = "Ya existe una institución con el mismo nombre.";
                UploadFile.Delete(tempId, "Institutions");
                return View(model);
            }

            var result = await _institutionService.SaveDtoAsync(institutionDto);

            if (result == null)
            {
                TempData["ErrorMessage"] = "Ha ocurrido un error al crear la institución.";
                UploadFile.Delete(tempId, "Institutions");
                return View(model);

            }

            if (model.LogoFile != null)
            {
                var tempPath = Path.Combine(Directory.GetCurrentDirectory(), $"wwwroot/Images/Institutions/{tempId}");

                var finalPath = Path.Combine(Directory.GetCurrentDirectory(), $"wwwroot/Images/Institutions/{result.Id}");

                if (Directory.Exists(tempPath))
                {
                    Directory.Move(tempPath, finalPath);

                    institutionDto.Id = result.Id;
                    institutionDto.LogoUrl = institutionDto.LogoUrl!.Replace(tempId, result.Id.ToString());

                    await _institutionService.UpdateDtoAsync(institutionDto,result.Id);
                }
            }

            TempData["SuccessMessage"] = "Institución creada exitosamente.";


            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        [Authorize(Roles = "Map")]
        public async Task<IActionResult> Edit(int id)
        {
            var model = await _institutionService.GetDtoById(id);

            if (model == null)
            {
                TempData["ErrorMessage"] = "La institución no existe.";
                return RedirectToAction(nameof(Index));
            }

            var modelVM = _mapper.Map<InstitutionViewModel>(model);

            return View(modelVM);
        }

        [HttpPost]
        [Authorize(Roles = "Map")]
        public async Task<IActionResult> Edit(int id, InstitutionViewModel model)
        {
            if(!ModelState.IsValid)
            {
                TempData["ErrorMessage"] = "Por favor, corrija los errores en el formulario.";
                return View(model);
            }

            var modelDto = await _institutionService.GetDtoById(id);

            if (modelDto == null)
            {
                TempData["ErrorMessage"] = "La institución no existe.";
                return RedirectToAction(nameof(Index));
            }

            var institutions = await _institutionService.GetAllListDto();

            if (institutions.Any(i => i.Id != id && i.Name.Equals(model.Name.Trim(), StringComparison.OrdinalIgnoreCase)))
            {
                model.LogoUrl = modelDto.LogoUrl;
                TempData["ErrorMessage"] = "Ya existe una institución con el mismo nombre.";
                return View(model);
            }

            modelDto = new InstitutionDto
            {
                Id = modelDto.Id,
                Name = model.Name,
                Acronym = model.Acronym,
                IsActive = modelDto.IsActive,
                RegistrationDate = modelDto.RegistrationDate,
                LogoUrl = modelDto.LogoUrl
            };

            if (model.LogoFile != null)
            {
                var extension = Path.GetExtension(model.LogoFile.FileName).ToLowerInvariant();
                var validExtensions = new[] { ".jpg", ".jpeg", ".png" };

                if (!validExtensions.Contains(extension))
                {
                    ModelState.AddModelError(nameof(model.LogoFile), "Solo se permiten imágenes JPG o PNG.");
                    return View(model);
                }

                if (model.LogoFile.Length > 5_242_880)
                {
                    ModelState.AddModelError(nameof(model.LogoFile), "La foto no puede pasar de 5 MB.");
                    return View(model);
                }


                var photoPath = UploadFile.Uploader(model.LogoFile, modelDto.Id.ToString(), "Institutions", true, modelDto.LogoUrl);
                modelDto.LogoUrl = photoPath;

            }

            var result = await _institutionService.UpdateDtoAsync(modelDto, id);

            if (result == null)
            {
                TempData["ErrorMessage"] = "Ha ocurrido un error al editar la institución.";
                return View(model);
            }

            TempData["SuccessMessage"] = "Institución editada exitosamente.";

            return RedirectToAction(nameof(Index));
        }

        // GET: InstitutionController/ToggleStatus/5
        [HttpPost]
        [Authorize(Roles = "Map")]
        public async Task<IActionResult> ToggleStatus(int id)
        {
            var model = await _institutionService.GetDtoById(id);

            if (model == null)
            {
                TempData["ErrorMessage"] = "La institución no existe.";
                return RedirectToAction(nameof(Index));
            }

            var result = await _institutionService.ToggleStatus(id);

            if(result == null)
            {
                TempData["ErrorMessage"] = "Ha ocurrido un error al cambiar el estado de la institución.";
                return RedirectToAction(nameof(Index));
            }

            TempData["SuccessMessage"] = model.IsActive ? "Institución desactivada exitosamente." : "Institución activada exitosamente.";

            return RedirectToAction(nameof(Index));
        }
       
    }
}
