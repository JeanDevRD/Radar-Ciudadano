using RadarCiudadano.Core.Domain.Common.Enums;

namespace RadarCiudadano.Core.Application.Helpers
{
    // Abierto -> En seguimiento -> Resuelto -> Cerrado
    public static class IncidentStateMachine
    {
        private static readonly IReadOnlyDictionary<IncidentStatus, IncidentStatus[]> Transitions =
            new Dictionary<IncidentStatus, IncidentStatus[]>
            {
                [IncidentStatus.Open] = [IncidentStatus.Monitoring],
                [IncidentStatus.Monitoring] = [IncidentStatus.Resolved],
                [IncidentStatus.Resolved] = [IncidentStatus.Closed],
                [IncidentStatus.Closed] = []
            };

        public static bool TryParse(string? value, out IncidentStatus status) =>
            Enum.TryParse(value, out status) && Enum.IsDefined(status);

        public static bool CanTransition(IncidentStatus from, IncidentStatus to) =>
            Transitions.TryGetValue(from, out var next) && next.Contains(to);

        public static IReadOnlyList<string> NextFrom(string? status) =>
            TryParse(status, out var current) && Transitions.TryGetValue(current, out var next)
                ? next.Select(s => s.ToString()).ToList()
                : [];

        // Solo se agregan reportes mientras el incidente sigue en gestión.
        public static bool IsOpen(string? status) =>
            TryParse(status, out var s) && s is IncidentStatus.Open or IncidentStatus.Monitoring;
    }
}
