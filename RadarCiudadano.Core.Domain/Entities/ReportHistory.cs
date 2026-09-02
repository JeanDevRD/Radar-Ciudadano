using RadarCiudadano.Core.Domain.Common;

namespace RadarCiudadano.Core.Domain.Entities
{
    public class ReportHistory : BaseEntityId<int>
    {
        public required int ReportId { get; set; }
        public Report? Report { get; set; }

        public string? UserId { get; set; }
        public DateTime ReportDate { get; set; }

        public required string ActionPerformed { get; set; }
        public string? PreviousStatus { get; set; }
        public string? NewStatus { get; set; }
        public string? Observations { get; set; }
    }
}