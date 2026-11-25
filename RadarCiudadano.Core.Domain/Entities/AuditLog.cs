using RadarCiudadano.Core.Domain.Common;

namespace RadarCiudadano.Core.Domain.Entities
{
    public class AuditLog : BaseEntityId<int>
    {
        // Vacío en acciones del sistema o intentos de login fallidos.
        public string? UserId { get; set; }
        public int? InstitutionId { get; set; }

        public required string Action { get; set; }
        public required string EntityName { get; set; }
        public string? EntityId { get; set; }
        public string? Details { get; set; }
        public string? IpAddress { get; set; }

        public DateTime CreatedAt { get; set; }
    }
}
