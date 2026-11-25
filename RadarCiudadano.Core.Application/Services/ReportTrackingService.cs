using RadarCiudadano.Core.Application.DTOs.Report;
using RadarCiudadano.Core.Application.Helpers;
using RadarCiudadano.Core.Application.Interfaces;
using RadarCiudadano.Core.Domain.Interfaces;

namespace RadarCiudadano.Core.Application.Services
{
    public class ReportTrackingService : IReportTrackingService
    {
        private readonly IReportRepository _reports;

        public ReportTrackingService(IReportRepository reports)
        {
            _reports = reports;
        }

        public async Task<PublicReportTrackingDto?> GetByCodeAsync(string trackingCode)
        {
            var code = trackingCode?.Trim().ToUpperInvariant();
            if (string.IsNullOrEmpty(code))
            {
                return null;
            }

            var report = await _reports.GetByTrackingCodeAsync(code);
            if (report is null)
            {
                return null;
            }

            var history = report.ReportHistories.OrderBy(h => h.ReportDate).ToList();

            var timeline = new List<PublicTimelineEntryDto>();
            foreach (var h in history.Where(h => h.NewStatus != null && h.NewStatus != h.PreviousStatus))
            {
                var label = CitizenStatus.Label(h.NewStatus);
                if (timeline.Count > 0 && timeline[^1].StatusLabel == label)
                {
                    continue;
                }

                timeline.Add(new PublicTimelineEntryDto { StatusLabel = label, Date = h.ReportDate });
            }

            var responses = history
                .Where(h => h.IsPublicResponse && !string.IsNullOrWhiteSpace(h.Observations))
                .Select(h => new PublicResponseDto { Message = h.Observations!, Date = h.ReportDate })
                .ToList();

            var lastUpdate = new[]
            {
                report.RegistrationDate,
                report.LastModifiedDate ?? report.RegistrationDate,
                history.LastOrDefault()?.ReportDate ?? report.RegistrationDate
            }.Max();

            return new PublicReportTrackingDto
            {
                TrackingCode = report.TrackingCode,
                InstitutionName = report.Institution?.Name ?? "—",
                StatusLabel = CitizenStatus.Label(report.Status),
                RegistrationDate = report.RegistrationDate,
                LastUpdateDate = lastUpdate,
                Timeline = timeline,
                Responses = responses
            };
        }
    }
}