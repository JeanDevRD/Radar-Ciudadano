using RadarCiudadano.Core.Application.DTOs.Email;
using RadarCiudadano.Core.Application.Helpers;
using RadarCiudadano.Core.Application.Interfaces;
using System.Net;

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
            Send(toEmail, "Hemos recibido tu reporte - Radar Ciudadano",
                Shell("Hemos recibido tu reporte",
                    Para($"Tu reporte para <strong>{Enc(institutionName)}</strong> fue registrado correctamente. Usa este código para consultar su estado cuando quieras:")
                    + CodeBox(trackingCode)
                    + Note("Guarda este código: es la única forma de consultar tu caso.")));

        public Task SendReportStatusChangedAsync(string toEmail, string trackingCode, string institutionName, string newStatus) =>
            Send(toEmail, $"Tu caso {trackingCode} cambió de estado",
                Shell("Tu caso avanzó",
                    Para($"El estado de tu reporte para <strong>{Enc(institutionName)}</strong> ahora es: <strong>{Enc(CitizenStatus.Label(newStatus))}</strong>.")
                    + CodeBox(trackingCode)
                    + Note("Puedes ver el detalle en \"Consultar mi caso\" con tu código.")));

        public Task SendReportResponseAsync(string toEmail, string trackingCode, string institutionName, string message) =>
            Send(toEmail, $"Respuesta a tu reporte {trackingCode}",
                Shell("Tienes una respuesta",
                    Para($"<strong>{Enc(institutionName)}</strong> respondió a tu reporte:")
                    + $"<div style='background:#f3f7fc;border-radius:6px;padding:16px 18px;margin:0 0 16px;color:#16233b;line-height:1.6'>{Enc(message).Replace("\r", "").Replace("\n", "<br>")}</div>"
                    + CodeBox(trackingCode)));

        public Task SendAssignmentAlertAsync(string toEmail, string managerName, string trackingCode, string? areaName) =>
            Send(toEmail, $"Nuevo reporte asignado: {trackingCode}",
                Shell("Tienes un reporte asignado",
                    Para($"Hola {Enc(managerName)}, se te asignó el reporte:")
                    + CodeBox(trackingCode)
                    + (string.IsNullOrWhiteSpace(areaName) ? "" : Para($"Área: <strong>{Enc(areaName)}</strong>"))
                    + Note("Ábrelo desde la consola de gestión.")));

        public Task SendAssignmentAlertAsync(string toEmail, string managerName, string trackingCode, string? subject, string? priority, string? areaName, string detailUrl) =>
           Send(toEmail, $"Nuevo reporte asignado: {trackingCode}",
               Shell("Tienes un reporte asignado",
                 Para($"Hola {Enc(managerName)}, se te asignó el siguiente reporte:")
                 + CodeBox(trackingCode)
                 + Para($"<strong>Asunto:</strong> {Enc(string.IsNullOrWhiteSpace(subject) ? "Sin asunto" : subject)}<br>"
                 + $"<strong>Prioridad:</strong> {Enc(ReportLabels.Priority(priority))}"
                 + (string.IsNullOrWhiteSpace(areaName) ? "" : $"<br><strong>Área:</strong> {Enc(areaName)}"))
                 + Button("Ver reporte", detailUrl)));

        private static string Button(string text, string url) =>
            $"<p style='text-align:center;margin:24px 0 0'><a href='{WebUtility.HtmlEncode(url)}' style='display:inline-block;background:#0b4ea2;color:#fff;padding:12px 28px;border-radius:6px;text-decoration:none;font-weight:bold'>{Enc(text)}</a></p>";
        private Task Send(string to, string subject, string html) =>
            _emailService.SendEmailAsync(new EmailRequestDto { To = to, Subject = subject, HtmlBody = html });

        private static string Enc(string value) => WebUtility.HtmlEncode(value);

        private static string Para(string html) =>
            $"<p style='color:#444;line-height:1.6;margin:0 0 16px'>{html}</p>";

        private static string Note(string text) =>
            $"<p style='color:#888;font-size:13px;margin:20px 0 0;text-align:center'>{Enc(text)}</p>";

        private static string CodeBox(string code) =>
            $"<p style='text-align:center;margin:20px 0'><span style='display:inline-block;background:#f3f7fc;border:1px solid #d3deee;border-radius:6px;padding:12px 26px;font-size:20px;font-weight:700;letter-spacing:.04em;color:#0a2a5e'>{Enc(code)}</span></p>";

        private static string Shell(string heading, string bodyHtml) => $@"<!DOCTYPE html>
<html>
<body style='margin:0;padding:0;background:#f3f7fc;font-family:sans-serif'>
  <table width='100%' cellpadding='0' cellspacing='0'>
    <tr><td align='center' style='padding:40px 16px'>
      <table width='560' cellpadding='0' cellspacing='0' style='background:#fff;border-radius:8px;overflow:hidden;border:1px solid #d3deee'>
        <tr><td style='background:#0a2a5e;padding:28px;text-align:center'>
          <h1 style='color:#fff;margin:0;font-size:22px'>Radar Ciudadano</h1>
        </td></tr>
        <tr><td style='padding:36px 32px'>
          <h2 style='color:#0a2a5e;margin:0 0 14px'>{heading}</h2>
          {bodyHtml}
        </td></tr>
        <tr><td style='background:#f3f7fc;padding:16px 32px;text-align:center'>
          <p style='color:#8896ad;font-size:12px;margin:0'>Radar Ciudadano — Escucha ciudadana para mejorar los servicios públicos</p>
        </td></tr>
      </table>
    </td></tr>
  </table>
</body>
</html>";
    }
}