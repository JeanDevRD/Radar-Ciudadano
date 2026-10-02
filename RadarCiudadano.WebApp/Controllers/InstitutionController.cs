using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Org.BouncyCastle.Ocsp;
using RadarCiudadano.Core.Application.DTOs.Institution;
using RadarCiudadano.Core.Application.Interfaces;
using RadarCiudadano.Core.Application.ViewModels.Institution;
using RadarCiudadano.WebApp.Helpers;
using System.Security.Cryptography.X509Certificates;

namespace RadarCiudadano.WebApp.Controllers
{
    public class InstitutionController : Controller
    {
        private readonly IMapper _mapper;
        private readonly IInstitutionService _institutionService;
        private readonly IAccountServiceForWebApp _accountService;
        public InstitutionController(IMapper mapper, IInstitutionService institutionService, IAccountServiceForWebApp accountService)
        {
            _mapper = mapper;
            _institutionService = institutionService;
            _accountService = accountService;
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
                RegistrationDate = DateTime.Now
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

                if (model.LogoFile.Length > 1_048_576)
                {
                    ModelState.AddModelError(nameof(model.LogoFile), "La foto no puede pasar de 1 MB.");
                    return View(model);
                }

                
                var photoPath = UploadFile.Uploader(model.LogoFile, tempId, "Institutions");
                institutionDto.LogoUrl = photoPath;

            }

            var result = await _institutionService.SaveDtoAsync(institutionDto);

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

            if (result == null)
            {
                TempData["ErrorMessage"] = "An error occurred while saving the institution.";
                UploadFile.Delete(tempId, "Institutions");
                return View(model);

            }

            TempData["SuccessMessage"] = "Institution creada exitosamente.";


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

            return View(model);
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

            if (model.LogoFile != null)
            {
                var extension = Path.GetExtension(model.LogoFile.FileName).ToLowerInvariant();
                var validExtensions = new[] { ".jpg", ".jpeg", ".png" };

                if (!validExtensions.Contains(extension))
                {
                    ModelState.AddModelError(nameof(model.LogoFile), "Solo se permiten imágenes JPG o PNG.");
                    return View(model);
                }

                if (model.LogoFile.Length > 1_048_576)
                {
                    ModelState.AddModelError(nameof(model.LogoFile), "La foto no puede pasar de 1 MB.");
                    return View(model);
                }


                var photoPath = UploadFile.Uploader(model.LogoFile, modelDto.Id.ToString(), "Institutions");
                modelDto.LogoUrl = photoPath;

            }

            var result = await _institutionService.UpdateDtoAsync(modelDto, id);

            if (result == null)
            {
                TempData["ErrorMessage"] = "A ocurrido un error al editar la institución.";
                UploadFile.Delete(modelDto.Id.ToString(), "Institutions");
                return View(model);
            }

            return View();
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
                TempData["ErrorMessage"] = "A ocurrido un error al cambiar el estado de la institución.";
                return RedirectToAction(nameof(Index));
            }

            return RedirectToAction(nameof(Index));
        }
       
    }
}
