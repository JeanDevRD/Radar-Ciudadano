namespace RadarCiudadano.Core.Application.DTOs.Dashboard
{
    // InstitutionId es obligatorio en el dashboard institucional y se ignora en el nacional.
    public record DashboardFilterDto(int? InstitutionId, DateTime? FromUtc, DateTime? ToUtcExclusive);

    public record LabelCountDto(string Label, int Count);

    public record TrendPointDto(string Label, int Received, int Resolved, double ResolutionRate);

    public record SlaDto(double? AvgFirstResponseHours, double? AvgCloseHours, int WithResponse, int Closed);

    public record KeywordCountDto(string Term, int Count);

    public record HeatmapCellDto(int Day, int Hour, int Count);

    public class InstitutionalDashboardDto
    {
        public int Total { get; set; }
        public List<LabelCountDto> ByCategory { get; set; } = [];
        public List<LabelCountDto> ByArea { get; set; } = [];
        public List<LabelCountDto> BySource { get; set; } = [];
        public List<LabelCountDto> ByPriority { get; set; } = [];
        public List<LabelCountDto> BySentiment { get; set; } = [];
        public List<TrendPointDto> Trend { get; set; } = [];   // siempre los últimos 12 meses
        public SlaDto Sla { get; set; } = new(null, null, 0, 0);
        public List<KeywordCountDto> Keywords { get; set; } = [];
        public List<HeatmapCellDto> Heatmap { get; set; } = [];
    }

    // ---------------------------------------------------------------------------------------------
    // RN-08: los DTOs del tablero nacional solo llevan conteos, porcentajes y términos agregados.
    // NO deben incluir asunto, comentario, correo, códigos de seguimiento ni ningún dato personal.
    // ---------------------------------------------------------------------------------------------

    public record InstitutionRankingDto(
        int InstitutionId,
        string Institution,
        string? Acronym,
        int Total,
        double ResolvedPercent,
        double? AvgFirstResponseHours,
        double? AvgCloseHours,
        string? PredominantSentiment);

    public record TrendAlertDto(string Term, int Institutions, int ThisWeek, int PreviousWeek, double? GrowthPercent);

    public class NationalDashboardDto
    {
        public int Total { get; set; }
        public List<InstitutionRankingDto> Ranking { get; set; } = [];
        public List<LabelCountDto> TopCategories { get; set; } = [];
        public List<KeywordCountDto> TopKeywords { get; set; } = [];
        public List<TrendAlertDto> Alerts { get; set; } = [];
    }
}
