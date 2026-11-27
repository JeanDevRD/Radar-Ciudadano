using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Radar_Ciudadano.Application.Abstractions;
using Radar_Ciudadano.Application.Institutions;

namespace Radar_Ciudadano.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
public sealed class InstitutionsController : ControllerBase
{
    private readonly IDispatcher _dispatcher;

    public InstitutionsController(IDispatcher dispatcher)
    {
        _dispatcher = dispatcher;
    }

    [HttpGet]
    [EnableRateLimiting("institutions")]
    [ProducesResponseType(typeof(IReadOnlyList<InstitutionSummaryDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<IReadOnlyList<InstitutionSummaryDto>>> GetActive(CancellationToken cancellationToken)
    {
        var institutions = await _dispatcher.QueryAsync(new GetActiveInstitutionsQuery(), cancellationToken);
        return Ok(institutions);
    }
}
