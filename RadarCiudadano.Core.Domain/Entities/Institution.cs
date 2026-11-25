using RadarCiudadano.Core.Domain.Common;

namespace RadarCiudadano.Core.Domain.Entities
{
    public class Institution : BaseEntityIdName<int>
    {
        public string? Acronym { get; set; }
        public string? LogoUrl { get; set; }
        public bool IsActive { get; set; }
        public DateTime RegistrationDate { get; set; }

        public ICollection<Area> Areas { get; set; } = [];
        public ICollection<Category> Categories { get; set; } = [];
        public ICollection<Incident> Incidents { get; set; } = [];
        public ICollection<Report> Reports { get; set; } = [];
        public ICollection<SourceConfiguration> SourceConfigurations { get; set; } = [];
    }
}