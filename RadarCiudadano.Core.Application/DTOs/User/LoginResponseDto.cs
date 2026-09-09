using System;
using System.Collections.Generic;
using System.Text;

namespace RadarCiudadano.Core.Application.DTOs.User
{
    public class LoginResponseDto
    {
        public bool HasError { get; set; }
        public List<string> Errors { get; set; } = [];

        public string Id { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string UserName { get; set; } = string.Empty;
        public bool IsVerified { get; set; }
        public string Role { get; set; } = string.Empty;

        public int? InstitucionId { get; set; }
        public int? AreaId { get; set; }
    }
}
