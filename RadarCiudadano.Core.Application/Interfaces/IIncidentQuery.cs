using RadarCiudadano.Core.Application.DTOs.Incident;
using System;
using System.Collections.Generic;
using System.Text;

namespace RadarCiudadano.Core.Application.Interfaces
{
    public interface IIncidentQuery
    {
        Task<List<IncidentDto>> GetOpenByInstitutionAsync(int institutionId);
    }
}
