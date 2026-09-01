using RadarCiudadano.Core.Domain.Common;

namespace RadarCiudadano.Core.Domain.Entities
{
    public class Area : BaseEntityIdName<int>
    {
        public required int InstitutionId { get; set; }
        public Institution? Institution { get; set; }

        public bool IsActive { get; set; }
        public ICollection<Report> Reports { get; set; } = [];

    }
}
