using Moq;
using RadarCiudadano.Core.Application.Services;
using RadarCiudadano.Core.Domain.Interfaces;
using Xunit;

namespace Radar_Ciudadano.Tests.Application;

public class TrackingCodeGeneratorTests
{
    private readonly Mock<IReportRepository> _reportRepoMock;
    private readonly TrackingCodeGenerator _generator;

    public TrackingCodeGeneratorTests()
    {
        _reportRepoMock = new Mock<IReportRepository>();
        _generator = new TrackingCodeGenerator(_reportRepoMock.Object);
    }

    [Fact]
    public async Task GenerateAsync_WhenCodeDoesNotExist_ReturnsValidTrackingCode()
    {
        // Arrange: El código no existe en la base de datos
        _reportRepoMock
            .Setup(r => r.TrackingCodeExistsAsync(It.IsAny<string>()))
            .ReturnsAsync(false);

        // Act
        var code = await _generator.GenerateAsync();

        // Assert: Cumple el formato RC-YYYY-XXXXXX
        Assert.NotNull(code);
        Assert.Matches(@"^RC-\d{4}-\d{6}$", code);
        _reportRepoMock.Verify(r => r.TrackingCodeExistsAsync(It.IsAny<string>()), Times.Once);
    }

    [Fact]
    public async Task GenerateAsync_WhenFirstCodeExists_RetriesUntilAvailable()
    {
        // Arrange: La primera vez colisiona, la segunda es único
        _reportRepoMock
            .SetupSequence(r => r.TrackingCodeExistsAsync(It.IsAny<string>()))
            .ReturnsAsync(true)
            .ReturnsAsync(false);

        // Act
        var code = await _generator.GenerateAsync();

        // Assert
        Assert.NotNull(code);
        Assert.Matches(@"^RC-\d{4}-\d{6}$", code);
        _reportRepoMock.Verify(r => r.TrackingCodeExistsAsync(It.IsAny<string>()), Times.Exactly(2));
    }

    [Fact]
    public async Task GenerateAsync_WhenMaxAttemptsExceeded_ThrowsInvalidOperationException()
    {
        // Arrange: Siempre colisiona
        _reportRepoMock
            .Setup(r => r.TrackingCodeExistsAsync(It.IsAny<string>()))
            .ReturnsAsync(true);

        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(() => _generator.GenerateAsync());
        _reportRepoMock.Verify(r => r.TrackingCodeExistsAsync(It.IsAny<string>()), Times.Exactly(10));
    }
}
