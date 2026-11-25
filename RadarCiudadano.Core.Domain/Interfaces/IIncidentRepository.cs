using RadarCiudadano.Core.Domain.Entities;

namespace RadarCiudadano.Core.Domain.Interfaces
{
    public interface IIncidentRepository : IBaseRepository<Incident>
    {
        // Incidente con sus reportes (sin borrados lógicos), con seguimiento de cambios.
        Task<Incident?> GetWithReportsAsync(int id);

        // Mayor secuencia usada en los códigos INC-{año}-NNNN de ese año (0 si no hay).
        Task<int> GetLastSequenceAsync(int year);
    }
}
