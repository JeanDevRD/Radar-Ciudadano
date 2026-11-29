using Moq;
using Radar_Ciudadano.Application.Reports;
using RadarCiudadano.Core.Application.DTOs.Report;
using RadarCiudadano.Core.Application.Interfaces;
using RadarCiudadano.Core.Domain.Common.Enums;
using Xunit;

namespace Radar_Ciudadano.Tests.WebApi;

public class GetReportByCodeHandlerTests
{
    private readonly Mock<IReportTrackingService> _trackingServiceMock;
    private readonly GetReportByCodeHandler _handler;

    public GetReportByCodeHandlerTests()
    {
        _trackingServiceMock = new Mock<IReportTrackingService>();
        _handler = new GetReportByCodeHandler(_trackingServiceMock.Object);
    }

    [Fact]
    public async Task HandleAsync_WhenReportExists_ReturnsMappedTrackingResponse()
    {
        // Arrange
        var code = "RC-2026-123456";
        var now = DateTime.UtcNow;

        _trackingServiceMock
            .Setup(t => t.GetByCodeAsync(code))
            .ReturnsAsync(new PublicReportTrackingDto
            {
                TrackingCode = code,
                InstitutionName = "Ministerio de Salud",
                StatusLabel = "En proceso",
                RegistrationDate = now.AddDays(-2),
                LastUpdateDate = now,
                Timeline = new List<PublicTimelineEntryDto>
                {
                    new() { StatusLabel = "Recibido", Date = now.AddDays(-2) },
                    new() { StatusLabel = "En proceso", Date = now }
                },
                Responses = new List<PublicResponseDto>
                {
                    new() { Message = "Se envió un equipo a inspeccionar.", Date = now }
                }
            });

        // Act
        var result = await _handler.HandleAsync(new GetReportByCodeQuery(code));

        // Assert
        Assert.NotNull(result);
        Assert.Equal(code, result.TrackingCode);
        Assert.Equal("Ministerio de Salud", result.InstitutionName);
        Assert.Equal("En proceso", result.Status);
        Assert.Equal(2, result.Timeline.Count);
        Assert.Single(result.Responses);
        Assert.Equal("Se envió un equipo a inspeccionar.", result.Responses[0].Message);
    }

    [Fact]
    public async Task HandleAsync_WhenReportDoesNotExist_ReturnsNull()
    {
        // Arrange
        _trackingServiceMock
            .Setup(t => t.GetByCodeAsync(It.IsAny<string>()))
            .ReturnsAsync((PublicReportTrackingDto?)null);

        // Act
        var result = await _handler.HandleAsync(new GetReportByCodeQuery("RC-9999-000000"));

        // Assert
        Assert.Null(result);
    }
}
