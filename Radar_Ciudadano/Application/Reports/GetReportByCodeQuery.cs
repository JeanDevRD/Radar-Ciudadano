using Radar_Ciudadano.Application.Abstractions;
using RadarCiudadano.Core.Application.Interfaces;

namespace Radar_Ciudadano.Application.Reports;

public sealed record ReportTimelineItemDto(string Status, DateTime Date);

public sealed record ReportPublicResponseDto(string Message, DateTime Date);

public sealed record ReportTrackingResponse(
    string TrackingCode,
    string InstitutionName,
    string Status,
    DateTime RegistrationDate,
    DateTime LastUpdateDate,
    IReadOnlyList<ReportTimelineItemDto> Timeline,
    IReadOnlyList<ReportPublicResponseDto> Responses);

public sealed record GetReportByCodeQuery(string Code) : IQuery<ReportTrackingResponse?>;

public sealed class GetReportByCodeHandler : IQueryHandler<GetReportByCodeQuery, ReportTrackingResponse?>
{
    private readonly IReportTrackingService _tracking;

    public GetReportByCodeHandler(IReportTrackingService tracking)
    {
        _tracking = tracking;
    }

    public async Task<ReportTrackingResponse?> HandleAsync(GetReportByCodeQuery query, CancellationToken cancellationToken = default)
    {
        var dto = await _tracking.GetByCodeAsync(query.Code);
        if (dto is null)
        {
            return null;
        }

        return new ReportTrackingResponse(
            dto.TrackingCode,
            dto.InstitutionName,
            dto.StatusLabel,
            dto.RegistrationDate,
            dto.LastUpdateDate,
            dto.Timeline.Select(t => new ReportTimelineItemDto(t.StatusLabel, t.Date)).ToList(),
            dto.Responses.Select(r => new ReportPublicResponseDto(r.Message, r.Date)).ToList());
    }
}
