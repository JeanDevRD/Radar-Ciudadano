using RadarCiudadano.Core.Domain.Common;

namespace RadarCiudadano.Core.Application.ViewModels.AuditLog
{
    public class AuditLogIndexViewModel
    {
        public required PageResult<AuditLogViewModel> Logs { get; set; }
        public required AuditLogFilterViewModel Filter { get; set; }
    }
}
