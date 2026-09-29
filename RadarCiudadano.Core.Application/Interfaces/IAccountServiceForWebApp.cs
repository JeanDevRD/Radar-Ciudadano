using RadarCiudadano.Core.Application.DTOs.User;
using System;
using System.Collections.Generic;
using System.Text;

namespace RadarCiudadano.Core.Application.Interfaces
{
    public interface IAccountServiceForWebApp : IBaseAccountService
    {
        Task<LoginResponseDto> AuthenticateAsync(LoginDto loginDto);
        Task<UserDto?> GetCurrentUserAsync();
        Task SignOutAsync();
    }
}
