using System;
using System.Collections.Generic;
using System.Text;

namespace RadarCiudadano.Core.Application.DTOs.User
{
    public class ForgotPasswordRequestDto
    {
        public required string Email { get; set; }
        public string? Origin { get; set; }
    }
}
