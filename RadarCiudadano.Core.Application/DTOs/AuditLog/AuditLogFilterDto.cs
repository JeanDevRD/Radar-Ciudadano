
namespace RadarCiudadano.Core.Application.DTOs.AuditLog
{
    public class AuditLogFilterDto
    {
        public int? InstitutionId { get; set; }
        public string? UserId { get; set; }
        public string? Action { get; set; }
        public DateTime? FromUtc { get; set; }
        public DateTime? ToUtcExclusive { get; set; }
    }
}
