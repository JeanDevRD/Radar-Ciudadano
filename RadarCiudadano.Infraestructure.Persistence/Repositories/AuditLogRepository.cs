using RadarCiudadano.Core.Domain.Entities;
using RadarCiudadano.Core.Domain.Interfaces;
using RadarCiudadano.Infraestructure.Persistence.Context;
using System;
using System.Collections.Generic;
using System.Text;

namespace RadarCiudadano.Infraestructure.Persistence.Repositories
{
    public class AuditLogRepository : BaseRepository<AuditLog>, IAuditLogRepository
    {
        public AuditLogRepository(RadarCiudadanoContext context) : base(context)
        {
        }

    }
}
