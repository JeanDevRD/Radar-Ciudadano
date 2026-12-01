using Moq;
using Radar_Ciudadano.Application.Institutions;
using RadarCiudadano.Core.Application.DTOs.Institution;
using RadarCiudadano.Core.Application.Interfaces;
using Xunit;

namespace Radar_Ciudadano.Tests.WebApi;

public class GetActiveInstitutionsHandlerTests
{
    private readonly Mock<IInstitutionService> _institutionServiceMock;
    private readonly GetActiveInstitutionsHandler _handler;

    public GetActiveInstitutionsHandlerTests()
    {
        _institutionServiceMock = new Mock<IInstitutionService>();
        _handler = new GetActiveInstitutionsHandler(_institutionServiceMock.Object);
    }

    [Fact]
    public async Task HandleAsync_FiltersOutInactiveInstitutions_AndSortsByName()
    {
        // Arrange
        var list = new List<InstitutionDto>
        {
            new() { Id = 1, Name = "Salud Pública", Acronym = "MSP", IsActive = true },
            new() { Id = 2, Name = "Educación", Acronym = "MINERD", IsActive = false },
            new() { Id = 3, Name = "Aguas y Alcantarillado", Acronym = "CAASD", IsActive = true }
        };

        _institutionServiceMock
            .Setup(s => s.GetAllListDto())
            .ReturnsAsync(list);

        // Act
        var result = await _handler.HandleAsync(new GetActiveInstitutionsQuery());

        // Assert: Solo trae las 2 activas ordenadas alfabéticamente
        Assert.Equal(2, result.Count);
        Assert.Equal("Aguas y Alcantarillado", result[0].Name);
        Assert.Equal("Salud Pública", result[1].Name);
        Assert.DoesNotContain(result, i => i.Name == "Educación");
    }

    [Fact]
    public async Task HandleAsync_WhenNoActiveInstitutions_ReturnsEmptyList()
    {
        // Arrange
        _institutionServiceMock
            .Setup(s => s.GetAllListDto())
            .ReturnsAsync(new List<InstitutionDto>
            {
                new() { Id = 1, Name = "Inactiva 1", IsActive = false }
            });

        // Act
        var result = await _handler.HandleAsync(new GetActiveInstitutionsQuery());

        // Assert
        Assert.Empty(result);
    }
}
