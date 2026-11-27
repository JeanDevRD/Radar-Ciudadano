using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Radar_Ciudadano.Application.Abstractions;
using Radar_Ciudadano.Application.Reports;

namespace Radar_Ciudadano.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
public sealed class ReportsController : ControllerBase
{
    private readonly IDispatcher _dispatcher;

    public ReportsController(IDispatcher dispatcher)
    {
        _dispatcher = dispatcher;
    }

    [HttpPost]
    [EnableRateLimiting("reports-create")]
    [ProducesResponseType(typeof(CreateReportResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status429TooManyRequests)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Create([FromBody] CreateReportRequest request, CancellationToken cancellationToken)
    {
        var result = await _dispatcher.SendAsync(
            new CreateReportCommand(
                request.InstitutionId,
                request.Subject,
                request.Comment,
                request.IsAnonymous,
                request.ContactEmail),
            cancellationToken);

        return result.Status switch
        {
            CreateReportStatus.Created when result.Report is not null =>
                CreatedAtAction(nameof(GetByCode), new { code = result.Report.TrackingCode }, result.Report),

            CreateReportStatus.InstitutionNotFound => Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Institución no encontrada",
                detail: "La institución indicada no existe o no está activa."),

            CreateReportStatus.Duplicate => Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "Reporte duplicado",
                detail: "Ya existe un reporte registrado con esos datos."),

            _ => ValidationProblem(new ValidationProblemDetails(new Dictionary<string, string[]>(result.Errors))
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Datos inválidos",
                Detail = "Uno o más campos no superaron la validación."
            })
        };
    }

    [HttpGet("{code}")]
    [EnableRateLimiting("reports-track")]
    [ProducesResponseType(typeof(ReportTrackingResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<ReportTrackingResponse>> GetByCode(string code, CancellationToken cancellationToken)
    {
        var report = await _dispatcher.QueryAsync(new GetReportByCodeQuery(code), cancellationToken);
        if (report is null)
        {
            return Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Reporte no encontrado",
                detail: $"No existe ningún reporte con el código de seguimiento '{code}'.");
        }

        return Ok(report);
    }
}
