using Moq;
using Radar_Ciudadano.Application.Reports;
using RadarCiudadano.Core.Application.DTOs.Institution;
using RadarCiudadano.Core.Application.DTOs.Report;
using RadarCiudadano.Core.Application.Interfaces;
using RadarCiudadano.Core.Domain.Common.Enums;
using Xunit;

namespace Radar_Ciudadano.Tests.WebApi;

public class CreateReportHandlerTests
{
    private readonly Mock<IInstitutionService> _institutionServiceMock;
    private readonly Mock<IReportIntakeService> _intakeServiceMock;
    private readonly CreateReportHandler _handler;

    public CreateReportHandlerTests()
    {
        _institutionServiceMock = new Mock<IInstitutionService>();
        _intakeServiceMock = new Mock<IReportIntakeService>();
        _handler = new CreateReportHandler(_institutionServiceMock.Object, _intakeServiceMock.Object);
    }

    [Fact]
    public async Task HandleAsync_WhenInstitutionDoesNotExistOrIsInactive_ReturnsNotFound()
    {
        // Arrange: Institución no activa
        _institutionServiceMock
            .Setup(s => s.GetDtoById(99))
            .ReturnsAsync(new InstitutionDto { Id = 99, Name = "Inactiva", IsActive = false });

        var command = new CreateReportCommand(99, "Asunto", "Comentario", true, null);

        // Act
        var result = await _handler.HandleAsync(command);

        // Assert
        Assert.Equal(CreateReportStatus.InstitutionNotFound, result.Status);
        _intakeServiceMock.Verify(i => i.CreateAsync(It.IsAny<ReportIntakeRequestDto>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task HandleAsync_WhenIntakeSucceeds_ReturnsSuccessWithTrackingCode()
    {
        // Arrange
        _institutionServiceMock
            .Setup(s => s.GetDtoById(1))
            .ReturnsAsync(new InstitutionDto { Id = 1, Name = "Activa", IsActive = true });

        _intakeServiceMock
            .Setup(i => i.CreateAsync(It.IsAny<ReportIntakeRequestDto>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(ReportIntakeResultDto.Created("RC-2026-654321", aiClassified: true));

        var command = new CreateReportCommand(1, "Bache en calle", "Hay un bache grande", true, null);

        // Act
        var result = await _handler.HandleAsync(command);

        // Assert
        Assert.Equal(CreateReportStatus.Created, result.Status);
        Assert.NotNull(result.Report);
        Assert.Equal("RC-2026-654321", result.Report.TrackingCode);
        Assert.Equal("Recibido", result.Report.Status);
    }

    [Fact]
    public async Task HandleAsync_WhenIntakeReportsDuplicate_ReturnsDuplicateFound()
    {
        // Arrange
        _institutionServiceMock
            .Setup(s => s.GetDtoById(1))
            .ReturnsAsync(new InstitutionDto { Id = 1, Name = "Activa", IsActive = true });

        _intakeServiceMock
            .Setup(i => i.CreateAsync(It.IsAny<ReportIntakeRequestDto>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(ReportIntakeResultDto.Duplicate());

        var command = new CreateReportCommand(1, "Asunto", "Comentario duplicado", true, null);

        // Act
        var result = await _handler.HandleAsync(command);

        // Assert
        Assert.Equal(CreateReportStatus.Duplicate, result.Status);
    }
}
