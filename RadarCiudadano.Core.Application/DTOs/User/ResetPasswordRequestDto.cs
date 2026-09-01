using System;
using System.Collections.Generic;
using System.Text;

namespace RadarCiudadano.Core.Application.DTOs.User
{
    public class ResetPasswordRequestDto
    {
        public required string UserId { get; set; }
        public required string Token { get; set; }
        public required string Password { get; set; }
        public required string ConfirmPassword { get; set; }
    }
}
