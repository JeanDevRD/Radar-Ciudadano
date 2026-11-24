using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using RadarCiudadano.Core.Application.DTOs.Email;
using RadarCiudadano.Core.Application.DTOs.User;
using RadarCiudadano.Core.Application.Interfaces;
using RadarCiudadano.Core.Domain.Common;
using RadarCiudadano.Core.Domain.Enums;
using RadarCiudadano.Core.Domain.Settings;
using RadarCiudadano.Infraestructure.Identity.Entities;
using System.Security.Cryptography;
using System.Text;

namespace RadarCiudadano.Infraestructure.Identity.Services
{
    public class BaseAccountService : IBaseAccountService
    {
        private readonly UserManager<AppUser> _userManager;
        private readonly IEmailService _emailService;
        

        protected BaseAccountService(UserManager<AppUser> userManager, IEmailService emailService)
        {
            _userManager = userManager;
            _emailService = emailService;
            
        }

        public virtual async Task<RegisterResponseDto> RegisterUser(SaveUserDto saveDto, string? origin, bool? isApi = false)
        {
            RegisterResponseDto response = new()
            {
                Id = "",
                FirstName = "",
                LastName = "",
                Email = "",
                UserName = "",
                HasError = false,
                ErrorMessage = []
            };

            var userWithSameUserName = await _userManager.FindByNameAsync(saveDto.UserName);
            if (userWithSameUserName != null)
            {
                response.HasError = true;
                response.ErrorMessage.Add("Ya existe un usuario con ese UserName");
                return response;
            }

            var userWithSameEmail = await _userManager.FindByEmailAsync(saveDto.Email);
            if (userWithSameEmail != null)
            {
                response.HasError = true;
                response.ErrorMessage.Add("Ya existe un usuario con ese Email");
                return response;
            }

            if (saveDto.Name.Any(char.IsDigit))
            {
                response.HasError = true;
                response.ErrorMessage.Add("El nombre no puede contener números.");
                return response;
            }

            if (saveDto.LastName.Any(char.IsDigit))
            {
                response.HasError = true;
                response.ErrorMessage.Add("El apellido no puede contener números.");
                return response;
            }

            if (!Enum.TryParse<Role>(saveDto.Role, true, out var roleToAssign))
            {
                response.HasError = true;
                response.ErrorMessage.Add("El rol especificado no es válido.");
                return response;
            }

            switch (roleToAssign)
            {
                case Role.Citizen:
                    response.HasError = true;
                    response.ErrorMessage.Add("Los ciudadanos no requieren cuenta; se identifican con su código de seguimiento.");
                    return response;

                case Role.Map:
                    response.HasError = true;
                    response.ErrorMessage.Add("El rol Map no puede crearse desde este flujo (se siembra directamente en base de datos).");
                    return response;

                case Role.Administrator:
                    if (saveDto.InstitucionId == null)
                    {
                        response.HasError = true;
                        response.ErrorMessage.Add("Debe especificar la institución para el Administrador Institucional.");
                        return response;
                    }
                    // CAMBIO: se quitó "saveDto.AreaId = null" — AreaId ya no
                    // existe en AppUser, y esta línea nunca llegaba a tocar la
                    // entidad de todos modos (era código muerto).
                    break;

                case Role.Manager:
                    if (saveDto.InstitucionId == null)
                    {
                        response.HasError = true;
                        response.ErrorMessage.Add("Debe especificar la institución para el Gestor Institucional.");
                        return response;
                    }
                    break;
            }

            // Todo usuario creado por este flujo es creado por un administrador (nunca autorregistro público)
            AppUser user = new()
            {
                Name = saveDto.Name,
                LastName = saveDto.LastName,
                Email = saveDto.Email,
                UserName = saveDto.UserName,
                PhoneNumber = saveDto.Phone,
                PhotoUrl = saveDto.PhotoUrl,
                InstitucionId = saveDto.InstitucionId,
                EmailConfirmed = false, // CAMBIO: se activa cuando el usuario define su contraseña (ver ResetPasswordAsync)
                Status = true           // el admin lo crea habilitado; EmailConfirmed controla si ya puede entrar
            };

            // CAMBIO: sin contraseña temporal generada ni enviada por correo
            // (no es buena práctica). El usuario la define al activar la
            // cuenta desde el enlace que recibe por email.
            var result = await _userManager.CreateAsync(user);

            if (!result.Succeeded)
            {
                response.HasError = true;
                response.ErrorMessage.AddRange(result.Errors.Select(e => e.Description));
                return response;
            }

            await _userManager.AddToRoleAsync(user, roleToAssign.ToString());

            try
            {
                var htmlBody = "<p>Se ha creado tu cuenta en RADAR CIUDADANO.</p>" +
                               "<p>Para activarla y definir tu contraseña, haz clic en el siguiente enlace (válido por 12 horas):</p>";

                // Mismo mecanismo de token que "olvidé mi contraseña": activar
                // una cuenta nueva y resetear una contraseña son, en el fondo,
                // la misma acción (definir contraseña con un token válido).
                if (isApi != true && !string.IsNullOrWhiteSpace(origin))
                {
                    var activationUri = await GetResetPasswordUri(user, origin);
                    htmlBody += $"<p><a href='{activationUri}'>Activar mi cuenta</a></p>";
                }
                else
                {
                    var activationToken = await GetResetPasswordToken(user);
                    htmlBody += $"<p>Token de activación: <strong>{activationToken}</strong></p>";
                }

                await _emailService.SendEmailAsync(new EmailRequestDto()
                {
                    To = saveDto.Email,
                    HtmlBody = htmlBody,
                    Subject = "Activa tu cuenta - RADAR CIUDADANO"
                });
            }
            catch
            {
                // El correo no debe bloquear la creación de la cuenta
            }

            response.Id = user.Id;
            response.Email = user.Email ?? "";
            response.UserName = user.UserName ?? "";
            response.FirstName = user.Name;
            response.LastName = user.LastName;

            return response;
        }

        public virtual async Task<EditResponseDto> EditUser(SaveUserDto saveDto, string? origin, bool? isCreated = false, bool? isApi = false)
        {
            EditResponseDto response = new()
            {
                Id = "",
                Email = "",
                UserName = "",
                Name = "",
                LastName = "",
                HasError = false,
                Errors = []
            };

            if (string.IsNullOrWhiteSpace(saveDto.Id))
            {
                response.HasError = true;
                response.Errors.Add("Debe indicar el Id del usuario a editar.");
                return response;
            }

            var userWithSameUserName = await _userManager.Users
                .FirstOrDefaultAsync(u => u.UserName == saveDto.UserName && u.Id != saveDto.Id);
            if (userWithSameUserName != null)
            {
                response.HasError = true;
                response.Errors.Add($"El nombre de usuario: {saveDto.UserName} ya está en uso.");
                return response;
            }

            var userWithSameEmail = await _userManager.Users
                .FirstOrDefaultAsync(u => u.Email == saveDto.Email && u.Id != saveDto.Id);
            if (userWithSameEmail != null)
            {
                response.HasError = true;
                response.Errors.Add($"El correo: {saveDto.Email} ya está en uso.");
                return response;
            }

            var user = await _userManager.FindByIdAsync(saveDto.Id);
            if (user == null)
            {
                response.HasError = true;
                response.Errors.Add("No existe una cuenta registrada con este usuario.");
                return response;
            }

            user.Name = saveDto.Name;
            user.LastName = saveDto.LastName;
            user.Email = saveDto.Email;
            user.UserName = saveDto.UserName;
            user.PhoneNumber = saveDto.Phone;
            user.PhotoUrl = saveDto.PhotoUrl;
            user.InstitucionId = saveDto.InstitucionId;

            bool isEditFlow = !(isCreated ?? false);

            if (!string.IsNullOrWhiteSpace(saveDto.Password) && isEditFlow)
            {
                var token = await _userManager.GeneratePasswordResetTokenAsync(user);
                var resetResult = await _userManager.ResetPasswordAsync(user, token, saveDto.Password);

                if (!resetResult.Succeeded)
                {
                    response.HasError = true;
                    response.Errors.AddRange(resetResult.Errors.Select(e => e.Description));
                    return response;
                }
            }

            var result = await _userManager.UpdateAsync(user);
            if (!result.Succeeded)
            {
                response.HasError = true;
                response.Errors.AddRange(result.Errors.Select(e => e.Description));
                return response;
            }

            if (!string.IsNullOrWhiteSpace(saveDto.Role) &&
                Enum.TryParse<Role>(saveDto.Role, true, out var newRole))
            {
                var targetRole = newRole.ToString();
                var currentRoles = await _userManager.GetRolesAsync(user);
                if (!currentRoles.Contains(targetRole))
                {
                    var addResult = await _userManager.AddToRoleAsync(user, targetRole);
                    if (addResult.Succeeded)
                    {
                        var rolesToRemove = currentRoles.Where(r => r != targetRole);
                        await _userManager.RemoveFromRolesAsync(user, rolesToRemove);
                    }
                }
            }

            var rolesList = await _userManager.GetRolesAsync(user);

            response.Id = user.Id;
            response.Email = user.Email ?? "";
            response.UserName = user.UserName ?? "";
            response.Name = user.Name;
            response.LastName = user.LastName;
            response.Role = rolesList.FirstOrDefault() ?? "";

            return response;
        }

        public virtual async Task<UserResponseDto> ForgotPasswordAsync(ForgotPasswordRequestDto request, bool? isApi = false)
        {
            UserResponseDto response = new() { HasError = false, Errors = [] };

            var user = await _userManager.FindByEmailAsync(request.Email);
            if (user == null)
            {
                response.HasError = true;
                response.Errors.Add("No existe una cuenta registrada con este correo.");
                return response;
            }

            // CAMBIO: ya no se toca Status aquí. Status es exclusivamente el
            // interruptor del administrador (activar/desactivar usuario);
            // pedir un reset de contraseña no debe alterarlo — si el admin
            // desactivó a este usuario, debe seguir desactivado.

            if (isApi != true)
            {
                var resetUri = await GetResetPasswordUri(user, request.Origin ?? "");
                await _emailService.SendEmailAsync(new EmailRequestDto()
                {
                    To = user.Email,
                    HtmlBody = $"<p>Por favor resetea tu contraseña visitando esta URL: <a href='{resetUri}'>Resetear contraseña</a></p>",
                    Subject = "Resetear contraseña - RADAR CIUDADANO"
                });
            }
            else
            {
                var resetToken = await GetResetPasswordToken(user);
                await _emailService.SendEmailAsync(new EmailRequestDto()
                {
                    To = user.Email,
                    HtmlBody = $"<p>Por favor resetea tu contraseña usando este token: <strong>{resetToken}</strong></p>",
                    Subject = "Resetear contraseña - RADAR CIUDADANO"
                });
            }

            return response;
        }

        public virtual async Task<UserResponseDto> ResetPasswordAsync(ResetPasswordRequestDto request)
        {
            UserResponseDto response = new() { HasError = false, Errors = [] };

            var user = await _userManager.FindByIdAsync(request.UserId);
            if (user == null)
            {
                response.HasError = true;
                response.Errors.Add("No existe una cuenta registrada con este usuario.");
                return response;
            }

            if (request.Password != request.ConfirmPassword)
            {
                response.HasError = true;
                response.Errors.Add("La contraseña y la confirmación de la contraseña no coinciden.");
                return response;
            }

            var token = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(request.Token));
            var result = await _userManager.ResetPasswordAsync(user, token, request.Password);

            if (!result.Succeeded)
            {
                response.HasError = true;
                response.Errors.AddRange(result.Errors.Select(e => e.Description));
                return response;
            }

            // CAMBIO: ya no se toca Status. EmailConfirmed = true es lo que
            // marca la cuenta como activada — este mismo método atiende tanto
            // la activación de una cuenta nueva como un "olvidé mi contraseña"
            // posterior; en ambos casos, llegar aquí con un token válido
            // significa que la persona controla ese correo.
            user.EmailConfirmed = true;
            await _userManager.UpdateAsync(user);

            return response;
        }

        public virtual async Task<UserResponseDto> DeleteAsync(string id)
        {
            UserResponseDto response = new() { HasError = false, Errors = [] };

            var user = await _userManager.FindByIdAsync(id);
            if (user == null)
            {
                response.HasError = true;
                response.Errors.Add("No existe una cuenta registrada con este usuario.");
                return response;
            }

            await _userManager.DeleteAsync(user);
            return response;
        }

        public virtual async Task<PageResult<UserDto>> GetUsersFiltered(UserFilterDto filter, int page, int pageSize)
        {
            var query = _userManager.Users.AsQueryable();

            if (!string.IsNullOrWhiteSpace(filter.SearchTerm))
            {
                var pattern = $"%{filter.SearchTerm.Trim()}%";
                query = query.Where(u =>
                    EF.Functions.ILike(u.Name, pattern) ||
                    EF.Functions.ILike(u.LastName, pattern) ||
                    (u.Email != null && EF.Functions.ILike(u.Email, pattern)) ||
                    (u.UserName != null && EF.Functions.ILike(u.UserName, pattern)));
            }

            if (filter.Status.HasValue)
            {
                query = query.Where(u => u.Status == filter.Status.Value);
            }

            if (filter.InstitucionId.HasValue)
            {
                query = query.Where(u => u.InstitucionId == filter.InstitucionId.Value);
            }

            if (!string.IsNullOrWhiteSpace(filter.Role))
            {
                var usersInRole = await _userManager.GetUsersInRoleAsync(filter.Role);
                var idsInRole = usersInRole.Select(u => u.Id).ToList();
                query = query.Where(u => idsInRole.Contains(u.Id));
            }

            var totalCount = await query.CountAsync();

            var users = await query
                .OrderBy(u => u.Name)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            var items = new List<UserDto>();
            foreach (var user in users)
            {
                items.Add(await MapToDto(user));
            }

            return new PageResult<UserDto>
            {
                Items = items,
                TotalCount = totalCount,
                Page = page,
                PageSize = pageSize
            };
        }

        public virtual async Task<UserDto?> GetUserByEmail(string email)
        {
            var user = await _userManager.FindByEmailAsync(email);
            return user == null ? null : await MapToDto(user);
        }

        public virtual async Task<UserDto?> GetUserById(string id)
        {
            var user = await _userManager.FindByIdAsync(id);
            return user == null ? null : await MapToDto(user);
        }

        public virtual async Task<UserDto?> GetUserByUserName(string userName)
        {
            var user = await _userManager.FindByNameAsync(userName);
            return user == null ? null : await MapToDto(user);
        }

        public virtual async Task<List<UserDto>> GetAllUser()
        {
            var listUsersDtos = new List<UserDto>();
            var users = await _userManager.Users.ToListAsync();

            foreach (var user in users)
            {
                listUsersDtos.Add(await MapToDto(user));
            }

            return listUsersDtos;
        }

        public virtual async Task<List<UserDto>> GetAllUsersByRole(string role)
        {
            var users = await _userManager.GetUsersInRoleAsync(role);
            var result = new List<UserDto>();

            foreach (var user in users)
            {
                result.Add(await MapToDto(user));
            }

            return result;
        }

        // OJO: este método sigue usando el token de confirmación de correo
        // nativo de Identity (GenerateEmailConfirmationTokenAsync /
        // ConfirmEmailAsync), que ya no es el mecanismo que usa el flujo de
        // activación (ahora es ResetPasswordAsync arriba). Lo dejo intacto
        // por si algo más lo llama, pero probablemente ya es código muerto —
        // confírmalo antes de borrarlo.
        public virtual async Task<string> ConfirmAccountAsync(string userId, string token)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
            {
                return "No existe una cuenta registrada con este usuario.";
            }

            token = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(token));
            var result = await _userManager.ConfirmEmailAsync(user, token);

            if (result.Succeeded)
            {
                // CAMBIO: ya no se toca Status aquí (mismo motivo que en ResetPasswordAsync).
                return $"Cuenta confirmada para {user.Email}. Ya puedes iniciar sesión.";
            }

            return $"Ocurrió un error al confirmar el correo {user.Email}.";
        }

        public virtual async Task<UserDto?> SetActivated(string id)
        {
            var user = await _userManager.FindByIdAsync(id.ToString());
            if (user == null) return null;

            // Este SÍ es el lugar correcto para tocar Status: es literalmente
            // el interruptor de activar/desactivar del administrador.
            if (user.Status)
            {
                user.Status = false;
            }
            else
            {
                user.Status = true;
            }

            var result = await _userManager.UpdateAsync(user);

            if (!result.Succeeded) return null;

            return await MapToDto(user);
        }

        #region Private methods

        private async Task<UserDto> MapToDto(AppUser user)
        {
            var rolesList = await _userManager.GetRolesAsync(user);

            return new UserDto()
            {
                Id = user.Id,
                Name = user.Name,
                LastName = user.LastName,
                Email = user.Email ?? "",
                UserName = user.UserName ?? "",
                Phone = user.PhoneNumber,
                PhotoUrl = user.PhotoUrl,
                IsVerified = user.EmailConfirmed,
                Status = user.Status,
                InstitucionId = user.InstitucionId,
                Role = rolesList.FirstOrDefault() ?? ""
            };
        }

        private async Task<string> GetVerificationEmailUri(AppUser user, string origin)
        {
            var token = await GetVerificationEmailToken(user);
            var route = "Login/ConfirmEmail";
            var completeUrl = new Uri(string.Concat(origin, "/", route));
            var verificationUri = QueryHelpers.AddQueryString(completeUrl.ToString(), "userId", user.Id);
            verificationUri = QueryHelpers.AddQueryString(verificationUri, "token", token);
            return verificationUri;
        }

        private async Task<string> GetVerificationEmailToken(AppUser user)
        {
            var token = await _userManager.GenerateEmailConfirmationTokenAsync(user);
            return WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));
        }

        private async Task<string> GetResetPasswordUri(AppUser user, string origin)
        {
            var token = await GetResetPasswordToken(user);
            var route = "Login/ResetPassword";
            var completeUrl = new Uri(string.Concat(origin, "/", route));
            var resetUri = QueryHelpers.AddQueryString(completeUrl.ToString(), "userId", user.Id);
            resetUri = QueryHelpers.AddQueryString(resetUri, "token", token);
            return resetUri;
        }

        private async Task<string> GetResetPasswordToken(AppUser user)
        {
            var token = await _userManager.GeneratePasswordResetTokenAsync(user);
            return WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));
        }

        #endregion
    }
}