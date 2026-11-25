using RadarCiudadano.Core.Application.DTOs.Report;
using System;
using System.Collections.Generic;
using System.Text;

namespace RadarCiudadano.Core.Application.Interfaces
{
    public interface IReportWorkflowService
    {
        Task<ReportWorkflowResult> ChangeStatusAsync(int reportId, ChangeReportStatusDto request, ReportActorDto actor);
        Task<ReportWorkflowResult> AssignAsync(int reportId, AssignReportDto request, ReportActorDto actor);
        Task<ReportWorkflowResult> AddResponseAsync(int reportId, AddReportResponseDto request, ReportActorDto actor);
        Task<ReportWorkflowResult> UpdateAiMetadataAsync(int reportId, UpdateAiMetadataDto request, ReportActorDto actor);
        Task<ReportWorkflowResult> DeleteAsync(int reportId, ReportActorDto actor);
    }
}

