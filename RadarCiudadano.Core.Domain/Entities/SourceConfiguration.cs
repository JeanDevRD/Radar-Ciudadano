using RadarCiudadano.Core.Domain.Common;

namespace RadarCiudadano.Core.Domain.Entities
{
    public class SourceConfiguration : BaseEntityId<int>
    {
        public required int InstitutionId { get; set; }
        public Institution? Institution { get; set; }

        // NUEVO: nombre visible de la fuente (ej. "Correo Registro ITLA",
        // "Canal de YouTube ITLA"), para el listado de administración.
        public required string Name { get; set; }

        public required string SourceType { get; set; }
        public required int ExtractionFrequencyMinutes { get; set; }
        public string? ParametersJson { get; set; }
        public DateTime? LastExecution { get; set; }

        // NUEVO: permite desactivar una fuente sin eliminarla.
        public bool IsActive { get; set; }
    }
}