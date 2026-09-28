using System;
using System.Collections.Generic;
using System.Text;

namespace RadarCiudadano.Core.Application.ViewModels.User
{
    public class ForgotPasswordRequestViewModel
    {
        public required string Email { get; set; }
        public string? Origin { get; set; }
    }
}
