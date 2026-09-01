using System;
using System.Collections.Generic;
using System.Text;

namespace RadarCiudadano.Core.Application.DTOs.User
{
    public class SaveUserDto
    {
        public string? Id { get; set; }
        public required string Name { get; set; }
        public required string LastName { get; set; }
        public string? InstitucionId { get; set; }
        public required string Email { get; set; }
        public required string UserName { get; set; }
        public required string Password { get; set; }
        public required string ConfirmPassword { get; set; }
        public required string Role { get; set; }
    }
}
