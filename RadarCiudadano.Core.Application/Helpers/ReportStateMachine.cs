using RadarCiudadano.Core.Domain.Common.Enums;

namespace RadarCiudadano.Core.Application.Helpers
{
    // Flujo del documento: cada estado solo puede pasar a los que se listan aquí.
    public static class ReportStateMachine
    {
        private static readonly IReadOnlyDictionary<ReportStatus, ReportStatus[]> Transitions =
            new Dictionary<ReportStatus, ReportStatus[]>
            {
                [ReportStatus.PendingClassification] = [ReportStatus.Open],
                [ReportStatus.Open] = [ReportStatus.UnderReview, ReportStatus.Assigned],
                [ReportStatus.UnderReview] = [ReportStatus.Assigned],
                [ReportStatus.Assigned] = [ReportStatus.InProgress],
                [ReportStatus.InProgress] = [ReportStatus.Resolved],
                [ReportStatus.Resolved] = [ReportStatus.Closed, ReportStatus.InProgress],   
                [ReportStatus.Closed] = []
            };

        public static bool TryParse(string? value, out ReportStatus status) =>
            Enum.TryParse(value, out status) && Enum.IsDefined(status);

        public static bool CanTransition(ReportStatus from, ReportStatus to) =>
            Transitions.TryGetValue(from, out var next) && next.Contains(to);

        public static bool IsReopen(ReportStatus from, ReportStatus to) =>
            from == ReportStatus.Resolved && to == ReportStatus.InProgress;

        // Estados a los que puede pasar un reporte, como texto para las vistas.
        public static IReadOnlyList<string> NextFrom(string? status) =>
            TryParse(status, out var current) && Transitions.TryGetValue(current, out var next)
                ? next.Select(s => s.ToString()).ToList()
                : [];

        // Solo se puede asignar o reasignar mientras el reporte está en gestión.
        public static bool CanAssign(string? status) =>
            TryParse(status, out var s)
            && s is ReportStatus.Open or ReportStatus.UnderReview or ReportStatus.Assigned or ReportStatus.InProgress;
    }
}