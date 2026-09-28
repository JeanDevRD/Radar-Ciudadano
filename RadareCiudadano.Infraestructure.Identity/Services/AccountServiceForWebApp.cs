using Microsoft.AspNetCore.Identity;
using RadarCiudadano.Core.Application.DTOs.User;
using RadarCiudadano.Core.Application.Interfaces;
using RadarCiudadano.Infraestructure.Identity.Entities;
using Microsoft.Extensions.Options;
using RadarCiudadano.Core.Domain.Settings;

namespace RadarCiudadano.Infraestructure.Identity.Services
{
    public class AccountServiceForApp : BaseAccountService, IAccountServiceForWebApp
    {
        private readonly UserManager<AppUser> _userManager;
        private readonly SignInManager<AppUser> _signInManager;

        public AccountServiceForApp(
            UserManager<AppUser> userManager,
            SignInManager<AppUser> signInManager,
            IEmailService emailService,
            IOptions<AppSettings> appSettings)
            : base(userManager, emailService, appSettings)
        {
            _userManager = userManager;
            _signInManager = signInManager;
        }

        public async Task<LoginResponseDto> AuthenticateAsync(LoginDto loginDto)
        {
            LoginResponseDto response = new()
            {
                Id = "",
                Name = "",
                LastName = "",
                Email = "",
                UserName = "",
                Role = "",
                HasError = false,
                Errors = []
            };

            var user = await _userManager.FindByNameAsync(loginDto.UserName);
            if (user == null)
            {
                response.HasError = true;
                response.Errors.Add($"No existe una cuenta registrada con el usuario: {loginDto.UserName}");
                return response;
            }

            // CAMBIO: mensaje actualizado — EmailConfirmed ya no representa el
            // flujo nativo de confirmación de correo de Identity, sino si el
            // usuario completó la activación por el enlace (ver
            // BaseAccountService.RegisterUser / ResetPasswordAsync).
            if (!user.EmailConfirmed)
            {
                response.HasError = true;
                response.Errors.Add($"La cuenta {loginDto.UserName} aún no ha sido activada. Revisa el enlace de activación que enviamos a tu correo.");
                return response;
            }

            if (!user.Status)
            {
                response.HasError = true;
                response.Errors.Add($"La cuenta {loginDto.UserName} está inactiva.");
                return response;
            }

            var result = await _signInManager.PasswordSignInAsync(user.UserName ?? "", loginDto.Password, false, lockoutOnFailure: true);

            if (!result.Succeeded)
            {
                response.HasError = true;
                response.Errors.Add(result.IsLockedOut
                    ? $"Tu cuenta {loginDto.UserName} ha sido bloqueada debido a múltiples intentos fallidos. Intenta de nuevo en 10 minutos."
                    : $"Las credenciales son incorrectas para el usuario: {user.UserName}");
                return response;
            }

            var rolesList = await _userManager.GetRolesAsync(user);

            response.Id = user.Id;
            response.Email = user.Email ?? "";
            response.UserName = user.UserName ?? "";
            response.Name = user.Name;
            response.LastName = user.LastName;
            response.IsVerified = user.EmailConfirmed;
            response.Role = rolesList.FirstOrDefault() ?? "";
            response.InstitucionId = user.InstitucionId;

            return response;
        }

        public async Task SignOutAsync()
        {
            await _signInManager.SignOutAsync();
        }
    }
}