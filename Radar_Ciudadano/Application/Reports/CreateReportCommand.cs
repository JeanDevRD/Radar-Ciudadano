using Radar_Ciudadano.Application.Abstractions;
using RadarCiudadano.Core.Application.DTOs.Report;
using RadarCiudadano.Core.Application.Interfaces;
using RadarCiudadano.Core.Domain.Common.Enums;
using System.ComponentModel.DataAnnotations;

namespace Radar_Ciudadano.Application.Reports;

public sealed class CreateReportRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "Debes indicar una institución válida.")]
    public int InstitutionId { get; set; }

    [MaxLength(250, ErrorMessage = "El asunto no puede superar los 250 caracteres.")]
    public string? Subject { get; set; }

    [Required(ErrorMessage = "El comentario es obligatorio.")]
    [MaxLength(4000, ErrorMessage = "El comentario no puede superar los 4000 caracteres.")]
    public string Comment { get; set; } = string.Empty;

    public bool IsAnonymous { get; set; } = true;

    [EmailAddress(ErrorMessage = "El correo de contacto no tiene un formato válido.")]
    [MaxLength(200, ErrorMessage = "El correo no puede superar los 200 caracteres.")]
    public string? ContactEmail { get; set; }
}

public sealed record CreateReportResponse(string TrackingCode, string Status);

public enum CreateReportStatus
{
    Created,
    InstitutionNotFound,
    ValidationFailed,
    Duplicate
}

public sealed class CreateReportCommandResult
{
    public CreateReportStatus Status { get; init; }
    public CreateReportResponse? Report { get; init; }
    public IReadOnlyDictionary<string, string[]> Errors { get; init; } = new Dictionary<string, string[]>();

    public static CreateReportCommandResult Success(CreateReportResponse report) =>
        new() { Status = CreateReportStatus.Created, Report = report };

    public static CreateReportCommandResult NotFound() =>
        new() { Status = CreateReportStatus.InstitutionNotFound };

    public static CreateReportCommandResult Invalid(IReadOnlyDictionary<string, string[]> errors) =>
        new() { Status = CreateReportStatus.ValidationFailed, Errors = errors };

    public static CreateReportCommandResult DuplicateFound() =>
        new() { Status = CreateReportStatus.Duplicate };
}

public sealed record CreateReportCommand(
    int InstitutionId,
    string? Subject,
    string Comment,
    bool IsAnonymous,
    string? ContactEmail) : ICommand<CreateReportCommandResult>;

public sealed class CreateReportHandler : ICommandHandler<CreateReportCommand, CreateReportCommandResult>
{
    private readonly IInstitutionService _institutions;
    private readonly IReportIntakeService _intake;

    public CreateReportHandler(IInstitutionService institutions, IReportIntakeService intake)
    {
        _institutions = institutions;
        _intake = intake;
    }

    public async Task<CreateReportCommandResult> HandleAsync(CreateReportCommand command, CancellationToken cancellationToken = default)
    {
        var institution = await _institutions.GetDtoById(command.InstitutionId);
        if (institution is null || !institution.IsActive)
        {
            return CreateReportCommandResult.NotFound();
        }

        var intakeResult = await _intake.CreateAsync(new ReportIntakeRequestDto
        {
            InstitutionId = command.InstitutionId,
            SourceChannel = nameof(SourceTypes.WebForm),
            Subject = command.Subject,
            Comment = command.Comment,
            IsAnonymous = command.IsAnonymous,
            ContactEmail = command.ContactEmail
        }, cancellationToken);

        return intakeResult.Outcome switch
        {
            ReportIntakeOutcome.Created when !string.IsNullOrWhiteSpace(intakeResult.TrackingCode) =>
                CreateReportCommandResult.Success(new CreateReportResponse(
                    intakeResult.TrackingCode,
                    intakeResult.AiClassified ? "Recibido" : "Pendiente de clasificación")),

            ReportIntakeOutcome.Duplicate =>
                CreateReportCommandResult.DuplicateFound(),

            _ => CreateReportCommandResult.Invalid(
                intakeResult.Errors
                    .GroupBy(e => e.Key)
                    .ToDictionary(g => g.Key, g => g.Select(e => e.Message).ToArray()))
        };
    }
}
