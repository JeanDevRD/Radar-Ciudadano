using System;
using System.Collections.Generic;
using System.Text;

namespace RadarCiudadano.Core.Application.ViewModels.User
{
    public class UserFilterViewModel
    {
        public string? SearchTerm { get; set; }
        public string? Role { get; set; }
        public bool? Status { get; set; }
        public int? InstitucionId { get; set; }
    }
}
