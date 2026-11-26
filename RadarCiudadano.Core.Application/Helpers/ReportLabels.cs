using RadarCiudadano.Core.Domain.Common.Enums;
using PriorityEnum = RadarCiudadano.Core.Domain.Common.Enums.Priority;
using SentimentEnum = RadarCiudadano.Core.Domain.Common.Enums.Sentiment;

namespace RadarCiudadano.Core.Application.Helpers
{
    // Etiquetas en español y clases de insignia para la consola de gestión.
    // (Para el ciudadano se usa CitizenStatus, que no distingue Pendiente de Abierto.)
    public static class ReportLabels
    {
        public const string NegativeSentimentFilter = "Negatives";

        public static readonly IReadOnlyList<(string Value, string Label)> StatusOptions =
        [
            (nameof(ReportStatus.PendingClassification), "Pendiente de clasificación"),
            (nameof(ReportStatus.Open), "Abierto"),
            (nameof(ReportStatus.UnderReview), "En revisión"),
            (nameof(ReportStatus.Assigned), "Asignado"),
            (nameof(ReportStatus.InProgress), "En proceso"),
            (nameof(ReportStatus.Resolved), "Resuelto"),
            (nameof(ReportStatus.Closed), "Cerrado")
        ];

        public static readonly IReadOnlyList<(string Value, string Label)> PriorityOptions =
        [
            (nameof(PriorityEnum.Low), "Baja"),
            (nameof(PriorityEnum.Medium), "Media"),
            (nameof(PriorityEnum.High), "Alta"),
            (nameof(PriorityEnum.Critical), "Crítica")
        ];

        public static readonly IReadOnlyList<(string Value, string Label)> SentimentOptions =
        [
            (nameof(SentimentEnum.Positive), "Positivo"),
            (nameof(SentimentEnum.Neutral), "Neutro"),
            (nameof(SentimentEnum.Negative), "Negativo"),
            (nameof(SentimentEnum.VeryNegative), "Muy negativo")
        ];

        public static readonly IReadOnlyList<(string Value, string Label)> SourceOptions =
        [
            (nameof(SourceTypes.WebForm), "Formulario web"),
            (nameof(SourceTypes.Email), "Correo"),
            (nameof(SourceTypes.Rss), "RSS"),
            (nameof(SourceTypes.YouTube), "YouTube"),
            (nameof(SourceTypes.Facebook), "Facebook"),
            (nameof(SourceTypes.X), "X")
        ];

        public static string Status(string? value) => Find(StatusOptions, value);
        public static string Priority(string? value) => Find(PriorityOptions, value);
        public static string Sentiment(string? value) => Find(SentimentOptions, value);
        public static string Source(string? value) => Find(SourceOptions, value);

        public static string StatusBadge(string? value) => value switch
        {
            nameof(ReportStatus.PendingClassification) => "badge-soft-warning",
            nameof(ReportStatus.Open) or nameof(ReportStatus.UnderReview) => "badge-soft-primary",
            nameof(ReportStatus.Assigned) or nameof(ReportStatus.InProgress) => "badge-soft-purple",
            nameof(ReportStatus.Resolved) => "badge-soft-success",
            _ => "badge-soft-muted"
        };

        public static string PriorityBadge(string? value) => value switch
        {
            nameof(PriorityEnum.Medium) => "badge-soft-primary",
            nameof(PriorityEnum.High) => "badge-soft-warning",
            nameof(PriorityEnum.Critical) => "badge-soft-danger",
            _ => "badge-soft-muted"
        };

        public static string SentimentBadge(string? value) => value switch
        {
            nameof(SentimentEnum.Positive) => "badge-soft-success",
            nameof(SentimentEnum.Negative) => "badge-soft-warning",
            nameof(SentimentEnum.VeryNegative) => "badge-soft-danger",
            _ => "badge-soft-muted"
        };

        private static string Find(IReadOnlyList<(string Value, string Label)> options, string? value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return "—";
            }

            var match = options.FirstOrDefault(o => o.Value == value);
            return match.Label ?? value;
        }
    }
}