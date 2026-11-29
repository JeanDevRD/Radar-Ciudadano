using Moq;
using RadarCiudadano.Core.Application.Services;
using RadarCiudadano.Core.Domain.Entities;
using RadarCiudadano.Core.Domain.Interfaces;
using Xunit;

namespace Radar_Ciudadano.Tests.Application;

public class ReportTrackingServiceTests
{
    private readonly Mock<IReportRepository> _reportsMock;
    private readonly ReportTrackingService _service;

    public ReportTrackingServiceTests()
    {
        _reportsMock = new Mock<IReportRepository>();
        _service = new ReportTrackingService(_reportsMock.Object);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task GetByCodeAsync_WhenCodeIsEmptyOrWhitespace_ReturnsNull(string? code)
    {
        var result = await _service.GetByCodeAsync(code!);
        Assert.Null(result);
        _reportsMock.Verify(r => r.GetByTrackingCodeAsync(It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task GetByCodeAsync_WhenReportNotFound_ReturnsNull()
    {
        _reportsMock
            .Setup(r => r.GetByTrackingCodeAsync("RC-2026-000001"))
            .ReturnsAsync((Report?)null);

        var result = await _service.GetByCodeAsync("rc-2026-000001");

        Assert.Null(result);
        _reportsMock.Verify(r => r.GetByTrackingCodeAsync("RC-2026-000001"), Times.Once);
    }

    [Fact]
    public async Task GetByCodeAsync_WhenReportExists_BuildsTimelineAndPublicResponsesCorrectly()
    {
        var date1 = new DateTime(2026, 11, 20, 10, 0, 0, DateTimeKind.Utc);
        var date2 = new DateTime(2026, 11, 21, 14, 0, 0, DateTimeKind.Utc);

        var report = new Report
        {
            Id = 1,
            TrackingCode = "RC-2026-123456",
            InstitutionId = 5,
            SourceChannel = "WebForm",
            Subject = "Fuga de agua",
            OriginalComment = "Fuga constante frente al parque",
            Status = "InProgress",
            RegistrationDate = date1,
            Institution = new Institution { Id = 5, Name = "CAASD" },
            ReportHistories = new List<ReportHistory>
            {
                new()
                {
                    Id = 1,
                    ReportId = 1,
                    ActionPerformed = "Creación",
                    ReportDate = date1,
                    PreviousStatus = null,
                    NewStatus = "Open",
                    IsPublicResponse = false
                },
                new()
                {
                    Id = 2,
                    ReportId = 1,
                    ActionPerformed = "Respuesta pública",
                    ReportDate = date2,
                    PreviousStatus = "Open",
                    NewStatus = "InProgress",
                    Observations = "Brigada asignada para reparación",
                    IsPublicResponse = true
                }
            }
        };

        _reportsMock
            .Setup(r => r.GetByTrackingCodeAsync("RC-2026-123456"))
            .ReturnsAsync(report);

        var result = await _service.GetByCodeAsync("RC-2026-123456");

        Assert.NotNull(result);
        Assert.Equal("RC-2026-123456", result.TrackingCode);
        Assert.Equal("CAASD", result.InstitutionName);
        Assert.Equal(2, result.Timeline.Count);
        Assert.Single(result.Responses);
        Assert.Equal("Brigada asignada para reparación", result.Responses[0].Message);
    }
}
