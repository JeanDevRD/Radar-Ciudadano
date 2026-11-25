using System;
using System.Collections.Generic;
using System.Text;

namespace RadarCiudadano.Core.Application.DTOs.AuditLog
{
    public class AuditLogDto
    {
        public required int Id { get; set; }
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
