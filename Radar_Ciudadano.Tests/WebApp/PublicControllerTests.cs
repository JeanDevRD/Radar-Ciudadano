using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Moq;
using RadarCiudadano.Core.Application.DTOs.Institution;
using RadarCiudadano.Core.Application.DTOs.Report;
using RadarCiudadano.Core.Application.Interfaces;
using RadarCiudadano.Core.Application.Services;
using RadarCiudadano.Core.Application.ViewModels.Report;
using RadarCiudadano.WebApp.Controllers;
using System.Security.Claims;
using Xunit;

namespace Radar_Ciudadano.Tests.WebApp;

public class PublicControllerTests
{
    private readonly Mock<IReportIntakeService> _intakeMock = new();
    private readonly Mock<IInstitutionService> _institutionsMock = new();
    private readonly Mock<IFileStorageService> _fileStorageMock = new();
    private readonly Mock<IReportTrackingService> _trackingMock = new();

    private readonly PublicController _controller;

    public PublicControllerTests()
    {
        _controller = new PublicController(
            _intakeMock.Object,
            _institutionsMock.Object,
            _fileStorageMock.Object,
            _trackingMock.Object);

        var httpContext = new DefaultHttpContext();
        var tempData = new TempDataDictionary(httpContext, Mock.Of<ITempDataProvider>());
        _controller.ControllerContext = new ControllerContext { HttpContext = httpContext };
        _controller.TempData = tempData;
    }

    [Fact]
    public async Task Report_Get_LoadsActiveInstitutions_AndReturnsView()
    {
        _institutionsMock
            .Setup(s => s.GetAllListDto())
            .ReturnsAsync(new List<InstitutionDto>
            {
                new() { Id = 1, Name = "Salud", IsActive = true },
                new() { Id = 2, Name = "Inactiva", IsActive = false }
            });

        var result = await _controller.Report();

        var viewResult = Assert.IsType<ViewResult>(result);
        Assert.IsType<SaveReportViewModel>(viewResult.Model);
    }

    [Fact]
    public async Task Report_Post_WhenHoneypotTriggered_RedirectsToHome()
    {
        var model = new SaveReportViewModel
        {
            Website = "http://spam-bot.com" // Honeypot antispam
        };

        var result = await _controller.Report(model);

        var redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal("Index", redirect.ActionName);
        Assert.Equal("Home", redirect.ControllerName);
        _intakeMock.Verify(i => i.CreateAsync(It.IsAny<ReportIntakeRequestDto>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Report_Post_WhenCreationSucceeds_SetsTempData_AndRedirectsToConfirmation()
    {
        var model = new SaveReportViewModel
        {
            InstitutionId = 1,
            Subject = "Bache",
            Comment = "Comentario válido",
            IsAnonymous = true
        };

        _institutionsMock
            .Setup(s => s.GetDtoById(1))
            .ReturnsAsync(new InstitutionDto { Id = 1, Name = "Obras Públicas", IsActive = true });

        _intakeMock
            .Setup(i => i.CreateAsync(It.IsAny<ReportIntakeRequestDto>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(ReportIntakeResultDto.Created("RC-2026-999888", aiClassified: true));

        var result = await _controller.Report(model);

        var redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal(nameof(PublicController.Confirmation), redirect.ActionName);
        Assert.Equal("RC-2026-999888", _controller.TempData["ReportTrackingCode"]);
    }

    [Fact]
    public async Task Track_Post_WhenValid_SearchesByCode_AndReturnsViewWithResults()
    {
        var model = new TrackReportViewModel
        {
            TrackingCode = "RC-2026-112233"
        };

        _trackingMock
            .Setup(t => t.GetByCodeAsync("RC-2026-112233"))
            .ReturnsAsync(new PublicReportTrackingDto
            {
                TrackingCode = "RC-2026-112233",
                InstitutionName = "Salud",
                StatusLabel = "Recibido"
            });

        var result = await _controller.Track(model);

        var viewResult = Assert.IsType<ViewResult>(result);
        var returnedModel = Assert.IsType<TrackReportViewModel>(viewResult.Model);
        Assert.True(returnedModel.Searched);
        Assert.NotNull(returnedModel.Result);
        Assert.Equal("RC-2026-112233", returnedModel.Result.TrackingCode);
    }
}
