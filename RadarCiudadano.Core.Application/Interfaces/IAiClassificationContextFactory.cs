using RadarCiudadano.Core.Application.DTOs.Ai;

namespace RadarCiudadano.Core.Application.Interfaces
{
    public interface IAiClassificationContextFactory
    {
        Task<AiClassificationRequest> BuildAsync(int institutionId, string? subject, string comment);
    }
}