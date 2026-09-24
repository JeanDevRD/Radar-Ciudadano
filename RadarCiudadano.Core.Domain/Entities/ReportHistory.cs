using RadarCiudadano.Core.Domain.Common;

namespace RadarCiudadano.Core.Domain.Entities
{
    public class ReportHistory : BaseEntityId<int>
    {
        public required int ReportId { get; set; }
        public Report? Report { get; set; }

        public string? UserId { get; set; }
        public DateTime ReportDate { get; set; }

        public required string ActionPerformed { get; set; }
        public string? PreviousStatus { get; set; }
        public string? NewStatus { get; set; }
        public string? Observations { get; set; }

        // NUEVO — RN-05: IP del gestor/administrador que hizo el cambio
        // (cambio de estado, reasignación, edición de prioridad, etc.).
        // El ciudadano nunca inicia sesión, así que en la fila de creación
        // del reporte (UserId = null) este campo se deja en null también.
        public string? IpAddress { get; set; }

        // NUEVO: true cuando esta entrada es una respuesta visible para el
        // ciudadano en la consulta pública por código (en vez de una acción
        // interna de gestión, que nunca se le muestra).
        public bool IsPublicResponse { get; set; }

    }
}