using System;
using System.Collections.Generic;
using System.Text;

namespace RadarCiudadano.Core.Application.ViewModels.AuditLog
{
    public class AuditLogViewModel
    {
        public int Id { get; set; }
        public string? UserId { get; set; }

        // La resuelve el controlador a partir del UserId.
        public string UserName { get; set; } = string.Empty;

        public string Action { get; set; } = string.Empty;
        public string EntityName { get; set; } = string.Empty;
        public string? EntityId { get; set; }
        public string? Details { get; set; }
        public string? IpAddress { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
