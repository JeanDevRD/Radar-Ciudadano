using Moq;
using RadarCiudadano.Core.Application.DTOs.Ai;
using RadarCiudadano.Core.Application.DTOs.Report;
using RadarCiudadano.Core.Application.Interfaces;
using RadarCiudadano.Core.Application.Services;
using RadarCiudadano.Core.Domain.Common.Enums;
using RadarCiudadano.Core.Domain.Interfaces;
using Microsoft.Extensions.Logging;
using Xunit;

namespace Radar_Ciudadano.Tests.Application;

public class ReportIntakeServiceTests
{
    private readonly Mock<IReportService> _reportServiceMock = new();
    private readonly Mock<IReportRepository> _reportRepoMock = new();
    private readonly Mock<IInstitutionService> _institutionServiceMock = new();
    private readonly Mock<ICategoryService> _categoryServiceMock = new();
    private readonly Mock<IAreaService> _areaServiceMock = new();
    private readonly Mock<IIncidentQuery> _incidentQueryMock = new();
    private readonly Mock<IAiClassifier> _classifierMock = new();
    private readonly Mock<ITrackingCodeGenerator> _codeGenMock = new();
    private readonly Mock<INotificationService> _notificationsMock = new();
    private readonly Mock<IAuditLogService> _auditMock = new();
    private readonly Mock<IAiClassificationContextFactory> _contextFactoryMock = new();
    private readonly Mock<ILogger<ReportIntakeService>> _loggerMock = new();

    private readonly ReportIntakeService _service;

    public ReportIntakeServiceTests()
    {
        _service = new ReportIntakeService(
            _reportServiceMock.Object,
            _reportRepoMock.Object,
            _institutionServiceMock.Object,
            _categoryServiceMock.Object,
            _areaServiceMock.Object,
            _incidentQueryMock.Object,
            _classifierMock.Object,
            _codeGenMock.Object,
            _notificationsMock.Object,
            _auditMock.Object,
            _contextFactoryMock.Object,
            _loggerMock.Object);
    }

    [Fact]
    public async Task CreateAsync_WhenCommentIsMissing_ReturnsInvalidWithFieldError()
    {
        var request = new ReportIntakeRequestDto
        {
            InstitutionId = 1,
            SourceChannel = nameof(SourceTypes.WebForm),
            Comment = "", // Vacío
            Subject = "Test"
        };

        var result = await _service.CreateAsync(request);

        Assert.Equal(ReportIntakeOutcome.Invalid, result.Outcome);
        Assert.Contains(result.Errors, e => e.Key == "Comment");
    }

    [Fact]
    public async Task CreateAsync_WhenExternalIdAlreadyExists_ReturnsDuplicate()
    {
        var request = new ReportIntakeRequestDto
        {
            InstitutionId = 1,
            SourceChannel = nameof(SourceTypes.WebForm),
            Comment = "Comentario de prueba",
            ExternalId = "EXT-9999"
        };

        _institutionServiceMock
            .Setup(s => s.GetDtoById(1))
            .ReturnsAsync(new RadarCiudadano.Core.Application.DTOs.Institution.InstitutionDto
            {
                Id = 1,
                Name = "Ayuntamiento",
                IsActive = true
            });

        _reportRepoMock
            .Setup(r => r.ExistsByExternalIdAsync(1, "EXT-9999"))
            .ReturnsAsync(true);

        var result = await _service.CreateAsync(request);

        Assert.Equal(ReportIntakeOutcome.Duplicate, result.Outcome);
    }

    [Fact]
    public async Task CreateAsync_WhenValidAndAiSucceeds_CreatesReportWithTrackingCode()
    {
        var request = new ReportIntakeRequestDto
        {
            InstitutionId = 1,
            SourceChannel = nameof(SourceTypes.WebForm),
            Comment = "Semáforo averiado en la esquina principal",
            Subject = "Semáforo",
            ContactEmail = "ciudadano@test.com"
        };

        _institutionServiceMock
            .Setup(s => s.GetDtoById(1))
            .ReturnsAsync(new RadarCiudadano.Core.Application.DTOs.Institution.InstitutionDto
            {
                Id = 1,
                Name = "INTRANT",
                IsActive = true
            });

        var aiRequest = new AiClassificationRequest(
            "Semáforo",
            request.Comment,
            [],
            [],
            []);

        _contextFactoryMock
            .Setup(c => c.BuildAsync(1, "Semáforo", request.Comment))
            .ReturnsAsync(aiRequest);

        _classifierMock
            .Setup(c => c.ClassifyAsync(It.IsAny<AiClassificationRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AiClassificationResult
            {
                Success = true,
                Priority = Priority.High,
                Sentiment = Sentiment.Negative,
                Summary = "Semáforo apagado",
                Keywords = "tránsito, semáforo"
            });

        _codeGenMock
            .Setup(g => g.GenerateAsync())
            .ReturnsAsync("RC-2026-112233");

        _reportServiceMock
            .Setup(r => r.SaveDtoAsync(It.IsAny<ReportDto>()))
            .ReturnsAsync(new ReportDto
            {
                Id = 10,
                TrackingCode = "RC-2026-112233",
                InstitutionId = 1,
                Subject = "Semáforo",
                OriginalComment = request.Comment,
                SourceChannel = "WebForm",
                Status = "Open"
            });

        var result = await _service.CreateAsync(request);

        Assert.Equal(ReportIntakeOutcome.Created, result.Outcome);
        Assert.Equal("RC-2026-112233", result.TrackingCode);
        Assert.True(result.AiClassified);
    }
}
