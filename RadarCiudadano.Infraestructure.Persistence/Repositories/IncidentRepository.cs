using Microsoft.EntityFrameworkCore;
using RadarCiudadano.Core.Domain.Entities;
using RadarCiudadano.Core.Domain.Interfaces;
using RadarCiudadano.Infraestructure.Persistence.Context;

namespace RadarCiudadano.Infraestructure.Persistence.Repositories
{
    public class IncidentRepository : BaseRepository<Incident>, IIncidentRepository
    {
        private readonly RadarCiudadanoContext _context;

        public IncidentRepository(RadarCiudadanoContext context) : base(context)
        {
            _context = context;
        }

        public Task<Incident?> GetWithReportsAsync(int id) =>
            _context.Incidents
                .Include(i => i.Reports)   // el filtro global excluye los reportes borrados
                .FirstOrDefaultAsync(i => i.Id == id);

        public async Task<int> GetLastSequenceAsync(int year)
        {
            var prefix = $"INC-{year}-";

            var codes = await _context.Incidents
                .Where(i => i.IncidentCode.StartsWith(prefix))
                .Select(i => i.IncidentCode)
                .ToListAsync();

            return codes
                .Select(c => int.TryParse(c.AsSpan(prefix.Length), out var n) ? n : 0)
                .DefaultIfEmpty(0)
                .Max();
        }
    }
}
