using System;
using System.Collections.Generic;
using System.Text;

namespace RadarCiudadano.Core.Application.DTOs.User
{
    public class JwtResponseDto
    {
        public bool? HasError { get; set; }
        public string? Error { get; set; }
    }
}
