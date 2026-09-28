using System;
using System.Collections.Generic;
using System.Text;

namespace RadarCiudadano.Core.Application.ViewModels.User
{
    public class EditResponseViewModel
    {
        public string? Id { get; set; }
        public string? Name { get; set; }
        public string? LastName { get; set; }
        public string? Email { get; set; }
        public string? UserName { get; set; }
        public bool IsVerified { get; set; }
        public string Role { get; set; } = string.Empty;
        public bool HasError { get; set; }
        public List<string> Errors { get; set; } = new List<string>();
    }
}
