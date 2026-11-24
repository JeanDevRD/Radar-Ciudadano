using RadarCiudadano.Core.Application.DTOs.Incident;
using RadarCiudadano.Core.Application.DTOs.Report;

namespace RadarCiudadano.Core.Application.Interfaces
{
    public interface IIncidentWorkflowService
    {
        Task<IncidentWorkflowResult> CreateAsync(CreateIncidentDto request, ReportActorDto actor);
        Task<IncidentWorkflowResult> LinkReportAsync(int incidentId, string? trackingCode, bool moveIfLinked, ReportActorDto actor);
        Task<IncidentWorkflowResult> UnlinkReportAsync(int incidentId, int reportId, ReportActorDto actor);
        Task<IncidentWorkflowResult> AcceptSuggestionAsync(int reportId, ReportActorDto actor);
        Task<IncidentWorkflowResult> IgnoreSuggestionAsync(int reportId, ReportActorDto actor);
        Task<IncidentWorkflowResult> ChangeStatusAsync(int incidentId, ChangeIncidentStatusDto request, ReportActorDto actor);
    }
}
