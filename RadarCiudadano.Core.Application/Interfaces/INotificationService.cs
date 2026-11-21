
namespace RadarCiudadano.Core.Application.Interfaces
{
    public interface INotificationService
    {
        Task SendReportReceivedAsync(string toEmail, string trackingCode, string institutionName);
        Task SendReportStatusChangedAsync(string toEmail, string trackingCode, string institutionName, string newStatus);
        Task SendReportResponseAsync(string toEmail, string trackingCode, string institutionName, string message);
        Task SendAssignmentAlertAsync(string toEmail, string managerName, string trackingCode, string? areaName);
        Task SendAssignmentAlertAsync(string toEmail, string managerName, string trackingCode, string? subject, string? priority, string? areaName, string detailUrl);
    }
}
