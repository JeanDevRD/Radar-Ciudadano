using System;
using System.Collections.Generic;
using System.Text;

namespace RadarCiudadano.Core.Application.ViewModels.User
{
    public class UserResponseViewModel
    {
        public bool HasError { get; set; }
        public List<string> Errors { get; set; } = [];
        public string? Message { get; set; }
    }
}
