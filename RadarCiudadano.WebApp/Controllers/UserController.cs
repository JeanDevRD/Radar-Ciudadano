using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using RadarCiudadano.Core.Application.DTOs.User;
using RadarCiudadano.Core.Application.Interfaces;
using RadarCiudadano.Core.Application.Services;
using RadarCiudadano.Core.Application.ViewModels.User;
using RadarCiudadano.Core.Domain.Common;
using RadarCiudadano.Core.Domain.Enums;
using RadarCiudadano.WebApp.Helpers;

namespace RadarCiudadano.WebApp.Controllers
{
    public class UserController : Controller
    {
        IMapper _mapper;
        IAccountServiceForWebApp _accountService;
        IInstitutionService _institutionService;
        IAuditLogService _audit;

        public UserController(IMapper mapper, IAccountServiceForWebApp accountService, IInstitutionService institutionService, IAuditLogService audit)
        {
            _mapper = mapper;
            _accountService = accountService;
            _institutionService = institutionService;
            _audit = audit;
        }

        [HttpGet]
        [Authorize(Roles = "Administrator,Map")]
        public async Task<IActionResult> Index(UserFilterViewModel filter, int page = 1, int pageSize = 20)
        {
            page = Math.Max(page, 1);
            pageSize = Math.Clamp(pageSize, 1, 100);

            if (ModelState.IsValid == false)
            {
                TempData["ErrorMessage"] = "Invalid filter parameters.";
                return View(new UserIndexViewModel
                {
                    Filter = filter,
                    Users = new PageResult<UserViewModel>
                    {
                        Items = [],
                        TotalCount = 0,
                        Page = 1,
                        PageSize = pageSize
                    }
                });
            }

            if (User.IsInRole("Administrator"))
            {
                var currentUser = await _accountService.GetCurrentUserAsync();

                if (currentUser?.InstitucionId == null)
                {
                    return Forbid();
                }

                filter.InstitucionId = currentUser.InstitucionId;
            }

            var pageResult = await _accountService.GetUsersFiltered(_mapper.Map<UserFilterDto>(filter), page, pageSize);

            return View(new UserIndexViewModel
            {
                Filter = filter,
                Users = new PageResult<UserViewModel>
                {
                    Items = _mapper.Map<List<UserViewModel>>(pageResult.Items),
                    TotalCount = pageResult.TotalCount,
                    Page = pageResult.Page,
                    PageSize = pageResult.PageSize
                }
            });
        }


        [HttpGet]
        [Authorize(Roles = "Administrator,Map")]
        public async Task<IActionResult> Create()
        {
            var userVM = new SaveUserViewModel();
            await LoadInstitutionsAsync(onlyActive: true);
            return View(userVM);

        }


        [HttpPost]
        [Authorize(Roles = "Administrator,Map")]
        public async Task<IActionResult> Create(SaveUserViewModel saveVM)
        {
            if (!ModelState.IsValid)
            {
                TempData["ErrorMessage"] = "Invalid user data.";
                await LoadInstitutionsAsync(onlyActive: true);
                return View(saveVM);
            }

            var currentUser = await _accountService.GetCurrentUserAsync();

            if (currentUser is null) return Forbid();

            if (User.IsInRole("Administrator"))
            {
                if (currentUser.InstitucionId is null) return Forbid();
                saveVM.InstitucionId = currentUser.InstitucionId;
                saveVM.Role = nameof(Role.Manager);          // el admin solo crea gestores
            }
            else if (saveVM.Role != nameof(Role.Administrator))
            {
                ModelState.AddModelError(nameof(saveVM.Role), "El MAP solo crea administradores institucionales.");
                await LoadInstitutionsAsync(onlyActive: true);
                return View(saveVM);
            }

            var saveDto = _mapper.Map<SaveUserDto>(saveVM);

            var tempId = Guid.NewGuid().ToString();

            if (saveVM.PhotoFile != null)
            {
                var extension = Path.GetExtension(saveVM.PhotoFile.FileName).ToLowerInvariant();
                var validExtensions = new[] { ".jpg", ".jpeg", ".png" };

                if (!validExtensions.Contains(extension))
                {
                    ModelState.AddModelError(nameof(saveVM.PhotoFile), "Solo se permiten imágenes JPG o PNG.");
                    await LoadInstitutionsAsync(onlyActive: true);
                    return View(saveVM);
                }

                if (saveVM.PhotoFile.Length > 5_242_880)
                {
                    ModelState.AddModelError(nameof(saveVM.PhotoFile), "La foto no puede pasar de 5 MB.");
                    await LoadInstitutionsAsync(onlyActive: true);
                    return View(saveVM);
                }

                
                var photoPath = UploadFile.Uploader(saveVM.PhotoFile, tempId, "Users");
                saveDto.PhotoUrl = photoPath;
            }



            var origin = $"{Request.Scheme}://{Request.Host}{Request.PathBase}";
            var result = await _accountService.RegisterUser(saveDto, origin);

            if (saveVM.PhotoFile != null && !string.IsNullOrEmpty(result.Id))
            {
                var tempPath = Path.Combine(Directory.GetCurrentDirectory(), $"wwwroot/Images/Users/{tempId}");

                var finalPath = Path.Combine(Directory.GetCurrentDirectory(), $"wwwroot/Images/Users/{result.Id}");

                if (Directory.Exists(tempPath))
                {
                    Directory.Move(tempPath, finalPath);

                    saveDto.Id = result.Id;
                    saveDto.PhotoUrl = saveDto.PhotoUrl!.Replace(tempId, result.Id!);

                    await _accountService.EditUser(saveDto, origin, isCreated: true);
                }
            }

            if (result.HasError)
            {
                TempData["ErrorMessage"] = string.Join(", ", result.ErrorMessage!);
                UploadFile.Delete(tempId, "Users");
                await LoadInstitutionsAsync(onlyActive: true);
                return View(saveVM);
            }

            await _audit.LogAsync("Creación de usuario", "User", result.Id, $"Nombre de usuario: {saveDto.UserName}");
            TempData["SuccessMessage"] = "Usuario creado exitosamente.";
            return RedirectToAction("Index");
        }




        [HttpGet]
        [Authorize(Roles = "Administrator,Map")]
        public async Task<IActionResult> Edit(string id)
        {
            var userDto = await _accountService.GetUserById(id);
            if (userDto == null)
            {
                TempData["ErrorMessage"] = "Usuario no encontrado.";
                return RedirectToAction("Index");
            }

            if (!await CanManageAsync(userDto))
            {
                TempData["ErrorMessage"] = "Usuario no encontrado.";
                return RedirectToAction("Index");
            }

            var saveUserViewModel = _mapper.Map<SaveUserViewModel>(userDto);

            await LoadInstitutionsAsync(onlyActive: true);

            return View(saveUserViewModel);
        }

        [HttpPost]
        [Authorize(Roles = "Administrator,Map")]
        public async Task<IActionResult> Edit(string id, SaveUserViewModel saveVM)
        {
            if (!ModelState.IsValid)
            {
                TempData["ErrorMessage"] = "Datos de usuario inválidos.";
                await LoadInstitutionsAsync(onlyActive: true); 
                return View(saveVM);
            }

            var userDto = await _accountService.GetUserById(id);

            if (userDto == null)
            {
                TempData["ErrorMessage"] = "Usuario no encontrado.";
                return RedirectToAction("Index");
            }

            if (!await CanManageAsync(userDto))
            {
                TempData["ErrorMessage"] = "Usuario no encontrado.";
                return RedirectToAction("Index");
            }

            var saveDto = _mapper.Map<SaveUserDto>(saveVM);
            saveDto.Id = id;                    // nunca el hidden del form
            saveDto.Password = string.Empty;    // aquí no se cambia contraseña
            saveDto.PhotoUrl = userDto.PhotoUrl;

            if (!User.IsInRole("Map"))
            {
                saveDto.Role = userDto.Role;                    // admin no cambia rol ni institución
                saveDto.InstitucionId = userDto.InstitucionId;
            }
            else if (saveDto.Role != userDto.Role && saveDto.Role is nameof(Role.Map) or nameof(Role.Citizen))
            {
                TempData["ErrorMessage"] = "Rol no permitido.";
                await LoadInstitutionsAsync(onlyActive: true);
                return View(saveVM);
            }

            saveDto.PhotoUrl = userDto.PhotoUrl;

            if (saveVM.PhotoFile != null)
            {
                var extension = Path.GetExtension(saveVM.PhotoFile.FileName).ToLowerInvariant();
                var validExtensions = new[] { ".jpg", ".jpeg", ".png" };

                if (!validExtensions.Contains(extension))
                {
                    ModelState.AddModelError(nameof(saveVM.PhotoFile), "Solo se permiten imágenes JPG o PNG.");
                    await LoadInstitutionsAsync(onlyActive: true); 
                    return View(saveVM);
                }

                if (saveVM.PhotoFile.Length > 5_242_880)
                {
                    ModelState.AddModelError(nameof(saveVM.PhotoFile), "La foto no puede pasar de 1 MB.");
                    await LoadInstitutionsAsync(onlyActive: true); 
                    return View(saveVM);
                }

                var Id = saveDto.Id ?? Guid.NewGuid().ToString();
                var photoPath = UploadFile.Uploader(saveVM.PhotoFile, Id, "Users", true, saveDto.PhotoUrl);
                saveDto.PhotoUrl = photoPath;

            }

            var origin = $"{Request.Scheme}://{Request.Host}{Request.PathBase}";

            var result = await _accountService.EditUser(saveDto, origin);

            if (result.HasError)
            {
                TempData["ErrorMessage"] = string.Join(", ", result.Errors!);
                await LoadInstitutionsAsync(onlyActive: true); 
                return View(saveVM);
            }

            TempData["SuccessMessage"] = "Usuario actualizado exitosamente.";
            await _audit.LogAsync("Edición de usuario", "User", saveDto.Id.ToString(), $"Nombre de usuario: {saveDto.UserName}");
            return RedirectToAction("Index");
        }

        [HttpPost]
        [Authorize(Roles = "Administrator,Map")]
        public async Task<IActionResult> ToggleStatus(string id)
        {

            var userDto = await _accountService.GetUserById(id);

            var me = await _accountService.GetCurrentUserAsync();
            if (me?.Id == id)
            {
                TempData["ErrorMessage"] = "No puedes desactivar tu propia cuenta.";
                return RedirectToAction("Index");
            }

            if (userDto == null)
            {
                TempData["ErrorMessage"] = "Usuario no encontrado.";
                return RedirectToAction("Index");
            }

            if (!await CanManageAsync(userDto))
            {
                TempData["ErrorMessage"] = "Usuario no encontrado.";
                return RedirectToAction("Index");
            }

            var updatedUserDto = await _accountService.SetActivated(id);

            if (updatedUserDto == null)
            {
                TempData["ErrorMessage"] = "Error al cambiar el estado del usuario.";
                return RedirectToAction("Index");
            }

            TempData["SuccessMessage"] = updatedUserDto.Status ? "Usuario activado exitosamente." : "Usuario desactivado exitosamente.";
            await _audit.LogAsync("Cambio de estado de usuario", "User", updatedUserDto.Id.ToString(), $"Nombre de usuario: {updatedUserDto.UserName}, Estado: {(updatedUserDto.Status ? "Activo" : "Inactivo")}");
            return RedirectToAction("Index");

        }

        // Helper
        private async Task<bool> CanManageAsync(UserDto target)
        {
            if (User.IsInRole("Map")) return true;
            var me = await _accountService.GetCurrentUserAsync();
            return me?.InstitucionId is not null
                && target.InstitucionId == me.InstitucionId
                && (target.Id == me.Id || target.Role == nameof(Role.Manager));
        }


        private async Task LoadInstitutionsAsync(bool onlyActive)
        {
            var institutions = await _institutionService.GetAllListDto();

            ViewData["Institutions"] = institutions
                .Where(i => !onlyActive || i.IsActive)
                .OrderBy(i => i.Name)
                .Select(i => new SelectListItem(i.Name, i.Id.ToString()))
                .ToList();
        }

    }
}