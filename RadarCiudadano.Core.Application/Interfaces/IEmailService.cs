using RadarCiudadano.Core.Application.DTOs.Email;
using System;
using System.Collections.Generic;
using System.Text;

namespace RadarCiudadano.Core.Application.Interfaces
{
    public interface IEmailService
    {
        Task SendEmailAsync(EmailRequestDto emailRequest);
        Task SendPatientActivationEmailAsync(string toEmail, string firstName, string userId, string resetToken);
    }
}
