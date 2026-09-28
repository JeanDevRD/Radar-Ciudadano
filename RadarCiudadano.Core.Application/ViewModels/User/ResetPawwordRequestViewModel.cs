using System;
using System.Collections.Generic;
using System.Text;

namespace RadarCiudadano.Core.Application.ViewModels.User
{
    public class ResetPasswordRequestViewModel
    {
        public required string UserId { get; set; }
        public required string Token { get; set; }
        public required string Password { get; set; }
        public required string ConfirmPassword { get; set; }
    }
}
