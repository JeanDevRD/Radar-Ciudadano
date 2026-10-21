
namespace RadarCiudadano.Core.Application.Interfaces
{
    public interface INotificationService
    {
        Task SendReportReceivedAsync(string toEmail, string trackingCode, string institutionName);
    }
}
