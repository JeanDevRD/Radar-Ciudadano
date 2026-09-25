using System;
using System.Collections.Generic;
using System.Text;

namespace RadarCiudadano.Core.Application.DTOs.User
{
    public class UserDto
    {
        public required string Id { get; set; }
        public required string Name { get; set; }
        public required string LastName { get; set; }
        public required string Email { get; set; }
        public required string UserName { get; set; }
        public string? Phone { get; set; }
        public string? PhotoUrl { get; set; }
        public int? InstitucionId { get; set; }
        public int? AreaId { get; set; }
        public bool IsVerified { get; set; }
        public bool IsActive { get; set; }
        public required string Role { get; set; }
    }
}