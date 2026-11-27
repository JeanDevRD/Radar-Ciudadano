using Radar_Ciudadano.Application.Abstractions;
using RadarCiudadano.Core.Application.Interfaces;

namespace Radar_Ciudadano.Application.Institutions;

public sealed record InstitutionSummaryDto(int Id, string Name, string? Acronym);

public sealed record GetActiveInstitutionsQuery : IQuery<IReadOnlyList<InstitutionSummaryDto>>;

public sealed class GetActiveInstitutionsHandler : IQueryHandler<GetActiveInstitutionsQuery, IReadOnlyList<InstitutionSummaryDto>>
{
    private readonly IInstitutionService _institutions;

    public GetActiveInstitutionsHandler(IInstitutionService institutions)
    {
        _institutions = institutions;
    }

    public async Task<IReadOnlyList<InstitutionSummaryDto>> HandleAsync(GetActiveInstitutionsQuery query, CancellationToken cancellationToken = default)
    {
        var all = await _institutions.GetAllListDto();

        return all
            .Where(i => i.IsActive)
            .OrderBy(i => i.Name)
            .Select(i => new InstitutionSummaryDto(i.Id, i.Name, i.Acronym))
            .ToList();
    }
}
