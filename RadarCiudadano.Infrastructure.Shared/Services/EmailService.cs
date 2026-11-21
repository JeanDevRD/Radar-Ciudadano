using RadarCiudadano.Core.Application.DTOs.Email;
using RadarCiudadano.Core.Application.Interfaces;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MimeKit;
using RadarCiudadano.Core.Domain.Settings;
namespace RadarCiudadano.Infrastructure.Shared.Services
{
    public class EmailService : IEmailService
    {
        private readonly MailSettings _mailSettings;
        private readonly AppSettings _appSettings;
        private readonly ILogger<EmailService> _logger;

        public EmailService(IOptions<MailSettings> mailSettings, IOptions<AppSettings> appSettings, ILogger<EmailService> logger)
        {
            _mailSettings = mailSettings.Value;
            _appSettings = appSettings.Value;
            _logger = logger;
        }

       

        public async Task SendEmailAsync(EmailRequestDto emailRequest)
        {
            try
            {
                var recipients = (emailRequest.ToRange ?? [])
                    .Append(emailRequest.To ?? string.Empty)
                    .Where(r => !string.IsNullOrWhiteSpace(r))
                    .Distinct()
                    .ToList();

                if (recipients.Count == 0)
                {
                    _logger.LogWarning("Se intentó enviar un correo sin destinatarios. Asunto: {Subject}", emailRequest.Subject);
                    return;
                }

                MimeMessage email = new()
                {
                    Sender = MailboxAddress.Parse(_mailSettings.EmailFrom),
                    Subject = emailRequest.Subject
                };

                foreach (var to in recipients)
                {
                    email.To.Add(MailboxAddress.Parse(to));
                }

                BodyBuilder bodyBuilder = new()
                {
                    HtmlBody = emailRequest.HtmlBody
                };

                email.Body = bodyBuilder.ToMessageBody();
                using MailKit.Net.Smtp.SmtpClient smtp = new();
                await smtp.ConnectAsync(_mailSettings.SmtpHost, _mailSettings.SmtpPort, MailKit.Security.SecureSocketOptions.StartTls);
                await smtp.AuthenticateAsync(_mailSettings.SmtpUser, _mailSettings.SmtpPass);
                await smtp.SendAsync(email);
                await smtp.DisconnectAsync(true);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An exception occured {Exception}.", ex);
            }
        }

        public async Task SendPatientActivationEmailAsync(string toEmail, string firstName, string userId, string resetToken)
        {
            var activationUrl = $"{_appSettings.FrontendBaseUrl}/reset-password?userId={userId}&token={resetToken}";

            await SendEmailAsync(new EmailRequestDto
            {
                To = toEmail,
                Subject = "Acceso a tu portal",
                HtmlBody = $@"<!DOCTYPE html>
<html>
<body style='margin:0;padding:0;background:#f0faf4;font-family:sans-serif'>
  <table width='100%' cellpadding='0' cellspacing='0'>
    <tr><td align='center' style='padding:40px 16px'>
      <table width='560' cellpadding='0' cellspacing='0' style='background:#fff;border-radius:12px;overflow:hidden;box-shadow:0 2px 12px rgba(0,0,0,0.08)'>
        <tr><td style='background:#1a7a4a;padding:32px;text-align:center'>
          <h1 style='color:#fff;margin:0;font-size:22px'>Smart-Medical IA</h1>
          <p style='color:#d0f0e0;margin:8px 0 0;font-size:14px'>Sistema de Análisis Médico</p>
        </td></tr>
        <tr><td style='padding:40px 32px'>
          <h2 style='color:#1a7a4a;margin:0 0 12px'>Hola, {firstName}!</h2>
          <p style='color:#444;line-height:1.6;margin:0 0 24px'>
             Te has registrado en el sistema. Haz clic en el botón de abajo para crear tu contraseña y acceder a tu portal
          </p>
          <table width='100%' cellpadding='0' cellspacing='0'>
            <tr><td align='center' style='padding:8px 0'>
              <a href='{activationUrl}' style='background:#1a7a4a;color:#fff;padding:14px 36px;border-radius:8px;text-decoration:none;font-weight:bold;font-size:15px;display:inline-block'>
                Activar mi cuenta
              </a>
            </td></tr>
          </table>
          <p style='color:#888;font-size:13px;margin:24px 0 0;text-align:center'>
            Este enlace es válido por 12 horas.<br>
            Si no esperabas este correo, puedes ignorarlo.
          </p>
        </td></tr>
        <tr><td style='background:#f8f8f8;padding:16px 32px;text-align:center'>
          <p style='color:#aaa;font-size:12px;margin:0'>Smart-Medical IA — Sistema de Análisis Médico</p>
        </td></tr>
      </table>
    </td></tr>
  </table>
</body>
</html>"
            });
        }

    }
}
