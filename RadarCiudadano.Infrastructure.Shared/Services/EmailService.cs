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
        private readonly ILogger<EmailService> _logger;

        public EmailService(IOptions<MailSettings> mailSettings, ILogger<EmailService> logger)
        {
            _mailSettings = mailSettings.Value;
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
    }
}
