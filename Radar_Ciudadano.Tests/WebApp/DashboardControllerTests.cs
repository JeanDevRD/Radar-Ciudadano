using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using RadarCiudadano.Core.Application.DTOs.Dashboard;
using RadarCiudadano.Core.Application.DTOs.User;
using RadarCiudadano.Core.Application.Interfaces;
using RadarCiudadano.WebApp.Controllers;
using System.Security.Claims;
using Xunit;

namespace Radar_Ciudadano.Tests.WebApp;

public class DashboardControllerTests
{
    private readonly Mock<IAccountServiceForWebApp> _accountServiceMock = new();
    private readonly Mock<IDashboardService> _dashboardServiceMock = new();
    private readonly Mock<IInstitutionService> _institutionServiceMock = new();

    private readonly DashboardController _controller;

    public DashboardControllerTests()
    {
        _controller = new DashboardController(
            _accountServiceMock.Object,
            _dashboardServiceMock.Object,
            _institutionServiceMock.Object);
    }

    private void SetUserRole(string role, int? institutionId = null)
    {
        var claims = new List<Claim> { new(ClaimTypes.Role, role) };
        var identity = new ClaimsIdentity(claims, "TestAuth");
        var claimsPrincipal = new ClaimsPrincipal(identity);

        _controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = claimsPrincipal }
        };

        if (institutionId.HasValue)
        {
            _accountServiceMock
                .Setup(a => a.GetCurrentUserAsync())
                .ReturnsAsync(new UserDto
                {
                    Id = "user-1",
                    Name = "Juan",
                    LastName = "Perez",
                    UserName = "manager",
                    Email = "manager@inst.gob.do",
                    InstitucionId = institutionId.Value,
                    Role = "Manager"
                });
        }
    }

    [Fact]
    public async Task NationalData_WhenMapRole_ReturnsAggregatedData()
    {
        SetUserRole("Map");

        _dashboardServiceMock
            .Setup(d => d.GetNationalAsync(It.IsAny<DashboardFilterDto>()))
            .ReturnsAsync(new NationalDashboardDto
            {
                Total = 150,
                Ranking = []
            });

        var result = await _controller.NationalData("month", null, null);

        var jsonResult = Assert.IsType<JsonResult>(result);
        var data = Assert.IsType<NationalDashboardDto>(jsonResult.Value);
        Assert.Equal(150, data.Total);
    }

    [Fact]
    public async Task InstitutionalData_WhenManagerRole_EnforcesSessionInstitutionScope()
    {
        // RN-07: el gestor solo ve los datos de su propia institución desde la sesión
        SetUserRole("Manager", institutionId: 7);

        _dashboardServiceMock
            .Setup(d => d.GetInstitutionalAsync(It.Is<DashboardFilterDto>(f => f.InstitutionId == 7)))
            .ReturnsAsync(new InstitutionalDashboardDto
            {
                Total = 45
            });

        var result = await _controller.InstitutionalData("month", null, null, institutionId: 999); // Intenta forzar otra por URL

        var jsonResult = Assert.IsType<JsonResult>(result);
        var data = Assert.IsType<InstitutionalDashboardDto>(jsonResult.Value);
        Assert.Equal(45, data.Total);
        _dashboardServiceMock.Verify(d => d.GetInstitutionalAsync(It.Is<DashboardFilterDto>(f => f.InstitutionId == 7)), Times.Once);
    }

    [Fact]
    public async Task InstitutionalData_WhenManagerHasNoInstitution_ReturnsForbid()
    {
        SetUserRole("Manager");
        _accountServiceMock
            .Setup(a => a.GetCurrentUserAsync())
            .ReturnsAsync(new UserDto
            {
                Id = "orphan",
                Name = "Sin",
                LastName = "Inst",
                UserName = "noinst",
                Email = "a@a.com",
                InstitucionId = null,
                Role = "Manager"
            });

        var result = await _controller.InstitutionalData("month", null, null, institutionId: null);

        Assert.IsType<ForbidResult>(result);
    }
}
