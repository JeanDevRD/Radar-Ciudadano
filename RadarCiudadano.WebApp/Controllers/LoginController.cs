using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using RadarCiudadano.Core.Application.DTOs.User;
using RadarCiudadano.Core.Application.Interfaces;
using RadarCiudadano.Core.Application.ViewModels.User;
using RadarCiudadano.Core.Domain.Enums;

namespace RadarCiudadano.WebApp.Controllers
{

    public class LoginController : Controller
    {
        IMapper _mapper;
        IAccountServiceForWebApp _accountService;
        IAuditLogService _audit;

        public LoginController(IMapper map, IAccountServiceForWebApp accountService, IAuditLogService audit)
        {
            _mapper = map;
            _accountService = accountService;
            _audit = audit;
        }


        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> Index()
        {

            var user = await _accountService.GetCurrentUserAsync();

            if (user != null)
            {
                if (user.Role == Role.Administrator.ToString())
                {
                    return RedirectToRoute(new { controller = "Dashboard", action = "Institutional" });
                }
                else if (user.Role == Role.Map.ToString())
                {
                    return RedirectToRoute(new { controller = "Dashboard", action = "National" });
                }
                else if (user.Role == Role.Manager.ToString())
                {
                    return RedirectToRoute(new { controller = "Dashboard", action = "Institutional" });
                }
            }

            return View(new LoginViewModel { Password = "", UserName = "" });
        }


        [HttpPost]
        [AllowAnonymous]
        public async Task<IActionResult> Index(LoginViewModel model)
        {

            if (!ModelState.IsValid)
            {
                ModelState.AddModelError(string.Empty, "Datos inválidos");
                await _audit.LogAsync("Intento de inicio de sesión", "User", null, $"Nombre de usuario: {model.UserName}");
                return View(model);
            }

            var userDto = _mapper.Map<LoginDto>(model);


            var result = await _accountService.AuthenticateAsync(userDto);

            if (result.HasError)
            {
                ModelState.AddModelError(
                string.Empty,
                string.Join(", ", result.Errors));
                await _audit.LogAsync("Intento de inicio de sesión", "User", null, $"Nombre de usuario: {model.UserName}");
                return View(model);
            }
            var user = await _accountService.GetCurrentUserAsync();
            await _audit.LogAsync("Inicio de sesión exitoso", "User", user?.Id.ToString(), $"Nombre de usuario: {user?.UserName}");

            if (result.Role == Role.Administrator.ToString())
            {
                return RedirectToRoute(new { controller = "Dashboard", action = "Institutional" });
            }
            else if (result.Role == Role.Map.ToString())
            {
                return RedirectToRoute(new { controller = "Dashboard", action = "National" });
            }
            else if (result.Role == Role.Manager.ToString())
            {
                return RedirectToRoute(new { controller = "Dashboard", action = "Institutional" });
            }

            return RedirectToAction("AccessDenied");
        }

        [Authorize]
        [HttpPost]
        public async Task<IActionResult> Logout()
        {
            var user = await _accountService.GetCurrentUserAsync();
            await _audit.LogAsync("Cierre de sesión", "User", user?.Id.ToString(), $"Nombre de usuario: {user?.UserName}");
            await _accountService.SignOutAsync();
            return RedirectToAction("Index", "Home");
        }

        public async Task<IActionResult> AccessDenied()
        {
            UserDto? userSession = await _accountService.GetCurrentUserAsync();

            if (userSession != null)
            {
                return View();
            }

            return RedirectToAction("Index");
        }

        public IActionResult SessionExpired()
        {
            TempData["Error"] = "Tu sesión ha expirado. Inicia sesión nuevamente.";
            return RedirectToAction("Index");
        }

        public async Task<IActionResult> ConfirmEmail(string userId, string token)
        {

            if (string.IsNullOrEmpty(userId) || string.IsNullOrEmpty(token))
            {
                TempData["Error"] = "El enlace de confirmación es inválido.";
                return RedirectToAction("Index");
            }

            var confirmed = await _accountService.ConfirmAccountAsync(userId, token);

            return View(confirmed);
        }

        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> ForgotPassword()
        {
            return View();
        }

        [HttpPost]
        [AllowAnonymous]
        public async Task<IActionResult> ForgotPassword(ForgotPasswordRequestViewModel model)
        {
            if (string.IsNullOrWhiteSpace(model.Email))
            {
                TempData["Error"] = "Debe ingresar su dirección de correo electrónico";
                return View();
            }
            var origin = $"{Request.Scheme}://{Request.Host}{Request.PathBase}";

            var request = new ForgotPasswordRequestDto
            {
                Email = model.Email.Trim(),
                Origin = origin
            };


            var result = await _accountService.ForgotPasswordAsync(request);

            if (result.HasError)
            {
                ModelState.AddModelError(
                string.Empty,
                string.Join(", ", result.Errors));

                return View();
            }
            TempData["Success"] = "Se ha enviado un correo electrónico con instrucciones para restablecer la contraseña.";

            return RedirectToAction("Index");

        }

        [HttpGet]
        public async Task<IActionResult> ResetPassword(string token, string userId)
        {
            if (string.IsNullOrEmpty(token) || string.IsNullOrEmpty(userId))
            {
                TempData["Error"] = "El enlace de restablecimiento de contraseña es inválido.";
                return RedirectToAction("Index");
            }
            var model = new ResetPasswordRequestViewModel
            {
                Token = token,
                UserId = userId,
                Password = "",
                ConfirmPassword = ""
            };
            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> ResetPassword(ResetPasswordRequestViewModel model)
        {
            if (!ModelState.IsValid)
            {
                ModelState.AddModelError(string.Empty, "Datos inválidos");
                return View(model);
            }

            var modelDto = _mapper.Map<ResetPasswordRequestDto>(model);

            var result = await _accountService.ResetPasswordAsync(modelDto);

            if (result.HasError)
            {
                ModelState.AddModelError(
                string.Empty,
                string.Join(", ", result.Errors));
                return View(model);
            }
            TempData["Success"] = "Se ha restablecido la contraseña correctamente. Ahora puedes iniciar sesión con tu nueva contraseña.";
            return RedirectToAction("Index");
        }


        [HttpGet]
        [Authorize]
        public async Task<IActionResult> ChangePassword()
        {
            var user = await _accountService.GetCurrentUserAsync();
            if (user == null)
            {
                return RedirectToAction("Index");
            }

            return View(new ForgotPasswordRequestViewModel { Email = user.Email });
        }

        [HttpPost, ActionName("ChangePassword")]
        [Authorize]
        public async Task<IActionResult> ChangePasswordPost()
        {
            var user = await _accountService.GetCurrentUserAsync();
            if (user == null)
            {
                return RedirectToAction("Index");
            }

            var origin = $"{Request.Scheme}://{Request.Host}{Request.PathBase}";
            var result = await _accountService.ForgotPasswordAsync(new ForgotPasswordRequestDto
            {
                Email = user.Email,
                Origin = origin
            });

            if (result.HasError)
            {
                ModelState.AddModelError(string.Empty, string.Join(", ", result.Errors));
                return View(new ForgotPasswordRequestViewModel { Email = user.Email });
            }

            TempData["SuccessMessage"] = "Te enviamos un enlace a tu correo para crear una contraseña nueva. Es válido por 12 horas.";

            return RedirectToRoute(new
            {
                controller = "Dashboard",
                action = user.Role == Role.Map.ToString() ? "National" : "Institutional"
            });
        }

    }
}
