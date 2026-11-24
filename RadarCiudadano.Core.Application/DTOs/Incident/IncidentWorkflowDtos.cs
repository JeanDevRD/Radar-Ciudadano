namespace RadarCiudadano.Core.Application.DTOs.Incident
{
    public record IncidentWorkflowResult(bool Success, string? Error = null, bool NotFound = false, int? Id = null)
    {
        public static IncidentWorkflowResult Ok(int? id = null) => new(true, Id: id);
        public static IncidentWorkflowResult Fail(string error) => new(false, error);
        public static IncidentWorkflowResult Missing() => new(false, "El incidente o el reporte no existe.", true);
    }

    public class CreateIncidentDto
    {
        public string? Title { get; set; }
        public List<int> ReportIds { get; set; } = [];
    }

    public class ChangeIncidentStatusDto
    {
        public required string NewStatus { get; set; }
        public string? Message { get; set; }
    }

    public class IncidentFilterDto
    {
        public required int InstitutionId { get; set; }
        public string? Status { get; set; }
        public string? SearchTerm { get; set; }
    }

    public class IncidentListItemDto
    {
        public int Id { get; set; }
        public string IncidentCode { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public DateTime OpeningDate { get; set; }
        public DateTime? ClosingDate { get; set; }
        public int ReportCount { get; set; }
    }

    public class IncidentReportRowDto
    {
        public int Id { get; set; }
        public string TrackingCode { get; set; } = string.Empty;
        public DateTime RegistrationDate { get; set; }
        public string? Title { get; set; }
        public string Status { get; set; } = string.Empty;
        public string? Priority { get; set; }
        public string? IncidentCode { get; set; }   // incidente al que ya pertenece, si lo hay
    }

    public class IncidentDetailDto
    {
        public int Id { get; set; }
        public string IncidentCode { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public DateTime OpeningDate { get; set; }
        public DateTime? ClosingDate { get; set; }
        public List<IncidentReportRowDto> Reports { get; set; } = [];
    }
}
