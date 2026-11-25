using RadarCiudadano.Core.Domain.Common.Enums;

namespace RadarCiudadano.Core.Application.Helpers
{
    public static class IncidentLabels
    {
        public static readonly IReadOnlyList<(string Value, string Label)> StatusOptions =
        [
            (nameof(IncidentStatus.Open), "Abierto"),
            (nameof(IncidentStatus.Monitoring), "En seguimiento"),
            (nameof(IncidentStatus.Resolved), "Resuelto"),
            (nameof(IncidentStatus.Closed), "Cerrado")
        ];

        public static string Status(string? value)
        {
            if (string.IsNullOrEmpty(value)) return "—";
            var match = StatusOptions.FirstOrDefault(o => o.Value == value);
            return match.Label ?? value;
        }

        public static string StatusBadge(string? value) => value switch
        {
            nameof(IncidentStatus.Open) => "badge-soft-primary",
            nameof(IncidentStatus.Monitoring) => "badge-soft-purple",
            nameof(IncidentStatus.Resolved) => "badge-soft-success",
            _ => "badge-soft-muted"
        };
    }
}
