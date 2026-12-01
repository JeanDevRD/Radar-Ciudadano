using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Moq;
using RadarCiudadano.Core.Application.DTOs.Incident;
using RadarCiudadano.Core.Application.DTOs.Institution;
using RadarCiudadano.Core.Application.DTOs.Report;
using RadarCiudadano.Core.Application.Interfaces;
using RadarCiudadano.Core.Application.Services;
using RadarCiudadano.Core.Domain.Common.Enums;
using RadarCiudadano.Core.Domain.Entities;
using RadarCiudadano.Core.Domain.Interfaces;
using Xunit;

namespace Radar_Ciudadano.Tests.Application;

public class IncidentWorkflowServiceTests
{
    private readonly Mock<IIncidentRepository> _incidentsMock = new();
    private readonly Mock<IReportRepository> _reportsMock = new();
    private readonly Mock<IInstitutionService> _institutionsMock = new();
    private readonly Mock<IAuditLogService> _auditMock = new();
    private readonly Mock<IServiceScopeFactory> _scopeFactoryMock = new();
    private readonly Mock<ILogger<IncidentWorkflowService>> _loggerMock = new();

    private readonly IncidentWorkflowService _service;

    public IncidentWorkflowServiceTests()
    {
        _service = new IncidentWorkflowService(
            _incidentsMock.Object,
            _reportsMock.Object,
            _institutionsMock.Object,
            _auditMock.Object,
            _scopeFactoryMock.Object,
            _loggerMock.Object);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task CreateAsync_WhenTitleIsEmpty_ReturnsFailure(string? title)
    {
        var request = new CreateIncidentDto
        {
            Title = title!,
            ReportIds = [1]
        };
        var actor = new ReportActorDto("user-1", 1, "127.0.0.1");

        var result = await _service.CreateAsync(request, actor);

        Assert.False(result.Success);
        Assert.Equal("Escribe el título del incidente.", result.Error);
    }

    [Fact]
    public async Task CreateAsync_WhenInstitutionIsInactive_ReturnsFailure()
    {
        var request = new CreateIncidentDto
        {
            Title = "Incidente de prueba",
            ReportIds = [1]
        };
        var actor = new ReportActorDto("user-1", 99, "127.0.0.1");

        _institutionsMock
            .Setup(s => s.GetDtoById(99))
            .ReturnsAsync(new InstitutionDto { Id = 99, Name = "Inactiva", IsActive = false });

        var result = await _service.CreateAsync(request, actor);

        Assert.False(result.Success);
        Assert.Equal("Tu institución no está activa.", result.Error);
    }

    [Fact]
    public async Task CreateAsync_WhenReportBelongsToDifferentInstitution_ReturnsFailure()
    {
        var request = new CreateIncidentDto
        {
            Title = "Avería general de tubería",
            ReportIds = [10]
        };
        var actor = new ReportActorDto("user-1", 1, "127.0.0.1"); // Institución 1

        _institutionsMock
            .Setup(s => s.GetDtoById(1))
            .ReturnsAsync(new InstitutionDto { Id = 1, Name = "CAASD", IsActive = true });

        // Reporte 10 pertenece a la Institución 2 (otra institución)
        var alienReport = new Report
        {
            Id = 10,
            InstitutionId = 2,
            TrackingCode = "RC-2026-000010",
            Subject = "Test",
            OriginalComment = "Comentario",
            SourceChannel = "WebForm",
            Status = "Open"
        };

        _reportsMock
            .Setup(r => r.GetByIdAsync(10))
            .ReturnsAsync(alienReport);

        var result = await _service.CreateAsync(request, actor);

        Assert.False(result.Success);
        Assert.Equal("Alguno de los reportes seleccionados no existe.", result.Error);
    }

    [Fact]
    public async Task CreateAsync_WhenValid_CreatesIncidentAndAudits()
    {
        var request = new CreateIncidentDto
        {
            Title = "Fallo masivo de energía",
            ReportIds = [5]
        };
        var actor = new ReportActorDto("user-1", 1, "127.0.0.1");

        _institutionsMock
            .Setup(s => s.GetDtoById(1))
            .ReturnsAsync(new InstitutionDto { Id = 1, Name = "EDESUR", IsActive = true });

        var report = new Report
        {
            Id = 5,
            InstitutionId = 1,
            TrackingCode = "RC-2026-000005",
            Subject = "Apagón",
            OriginalComment = "Sin luz desde la mañana",
            SourceChannel = "WebForm",
            Status = "Open"
        };

        _reportsMock
            .Setup(r => r.GetByIdAsync(5))
            .ReturnsAsync(report);

        _incidentsMock
            .Setup(i => i.AddAsync(It.IsAny<Incident>()))
            .ReturnsAsync((Incident inc) => { inc.Id = 100; return inc; });

        var result = await _service.CreateAsync(request, actor);

        Assert.True(result.Success);
        Assert.Equal(100, result.Id);
        _incidentsMock.Verify(i => i.AddAsync(It.IsAny<Incident>()), Times.Once);
        _auditMock.Verify(a => a.LogAsync("Creación de incidente", "Incident", "100", It.IsAny<string>(), "user-1", 1), Times.Once);
    }
}
