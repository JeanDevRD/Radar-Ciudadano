using RadarCiudadano.Core.Application.DTOs.Email;
using RadarCiudadano.Core.Application.Interfaces;

namespace RadarCiudadano.Infrastructure.Shared.Services
{
    public class NotificationService : INotificationService
    {
        private readonly IEmailService _emailService;

        public NotificationService(IEmailService emailService)
        {
            _emailService = emailService;
        }

        public Task SendReportReceivedAsync(string toEmail, string trackingCode, string institutionName) =>
            _emailService.SendEmailAsync(new EmailRequestDto
            {
                To = toEmail,
                Subject = "Hemos recibido tu reporte - Radar Ciudadano",
                HtmlBody = BuildReportReceivedHtml(trackingCode, institutionName)
            });

        private static string BuildReportReceivedHtml(string trackingCode, string institutionName) => $@"<!DOCTYPE html>
<html>
<body style='margin:0;padding:0;background:#f5f6f8;font-family:sans-serif'>
  <table width='100%' cellpadding='0' cellspacing='0'>
    <tr><td align='center' style='padding:40px 16px'>
      <table width='560' cellpadding='0' cellspacing='0' style='background:#fff;border-radius:12px;overflow:hidden;box-shadow:0 2px 12px rgba(0,0,0,0.08)'>
        <tr><td style='background:#1f4e8c;padding:32px;text-align:center'>
          <h1 style='color:#fff;margin:0;font-size:22px'>Radar Ciudadano</h1>
        </td></tr>
        <tr><td style='padding:40px 32px'>
          <h2 style='color:#1f4e8c;margin:0 0 12px'>Hemos recibido tu reporte</h2>
          <p style='color:#444;line-height:1.6;margin:0 0 20px'>
            Tu reporte para <strong>{institutionName}</strong> fue registrado correctamente. Usa este código para consultar su estado cuando quieras:
          </p>
          <table width='100%' cellpadding='0' cellspacing='0'>
            <tr><td align='center' style='padding:8px 0'>
              <span style='display:inline-block;background:#f5f6f8;border:1px solid #d9dee7;border-radius:8px;padding:14px 28px;font-size:20px;font-weight:700;letter-spacing:.04em;color:#16233b'>
                {trackingCode}
              </span>
            </td></tr>
          </table>
          <p style='color:#888;font-size:13px;margin:24px 0 0;text-align:center'>
            Guarda este código: es la única forma de consultar tu caso.
          </p>
        </td></tr>
        <tr><td style='background:#f8f8f8;padding:16px 32px;text-align:center'>
          <p style='color:#aaa;font-size:12px;margin:0'>Radar Ciudadano — Escucha ciudadana para mejorar los servicios públicos</p>
        </td></tr>
      </table>
    </td></tr>
  </table>
</body>
</html>";
    }
}