using System;
using System.Collections.Generic;
using System.Text;

namespace RadarCiudadano.Core.Application.ViewModels.User
{
    public class LoginViewModel
    {
        public required string UserName { get; set; }
        public required string Password { get; set; }
    }
}
