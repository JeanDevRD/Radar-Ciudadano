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

       

        public Task SendEmailAsync(EmailRequestDto emailRequest)
        {
            // Ejecución en segundo plano para no bloquear la respuesta HTTP
            _ = Task.Run(async () =>
            {
                await ExecuteSendEmailAsync(emailRequest);
            });

            return Task.CompletedTask;
        }

        private async Task ExecuteSendEmailAsync(EmailRequestDto emailRequest)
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
                smtp.Timeout = 10000; // 10 segundos máximo para evitar bloquear recursos
                await smtp.ConnectAsync(_mailSettings.SmtpHost, _mailSettings.SmtpPort, MailKit.Security.SecureSocketOptions.StartTls);
                await smtp.AuthenticateAsync(_mailSettings.SmtpUser, _mailSettings.SmtpPass);
                await smtp.SendAsync(email);
                await smtp.DisconnectAsync(true);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ocurrió un error al enviar correo en segundo plano para el asunto {Subject}.", emailRequest.Subject);
            }
        }
    }
}
