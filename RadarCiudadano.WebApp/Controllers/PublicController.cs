using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.RateLimiting;
using RadarCiudadano.Core.Application.DTOs.Report;
using RadarCiudadano.Core.Application.Interfaces;
using RadarCiudadano.Core.Application.Services;
using RadarCiudadano.Core.Application.ViewModels.Report;
using RadarCiudadano.Core.Domain.Common.Enums;

namespace RadarCiudadano.WebApp.Controllers
{
    public class PublicController : Controller
    {
        private const string ConfirmationCodeKey = "ReportTrackingCode";

        private readonly IReportIntakeService _intake;
        private readonly IInstitutionService _institutions;
        private readonly IFileStorageService _fileStorage;
        private readonly IReportTrackingService _tracking;

        public PublicController(IReportIntakeService intake, IInstitutionService institutions, IFileStorageService fileStorage, IReportTrackingService tracking)
        {
            _intake = intake;
            _institutions = institutions;
            _fileStorage = fileStorage;
            _tracking = tracking;
        }

        [HttpGet]
        public async Task<IActionResult> Report()
        {
            await LoadInstitutionsAsync();
            return View(new SaveReportViewModel());
        }

        [HttpPost]
        [EnableRateLimiting("public")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Report(SaveReportViewModel model)
        {
            if (!string.IsNullOrEmpty(model.Website))
            {
                return RedirectToAction("Index", "Home");
            }

            if (!ModelState.IsValid)
            {
                await LoadInstitutionsAsync();
                return View(model);
            }

            var institution = await _institutions.GetDtoById(model.InstitutionId);
            if (institution is null || !institution.IsActive)
            {
                ModelState.AddModelError(nameof(model.InstitutionId), "Selecciona una institución activa.");
                await LoadInstitutionsAsync();
                return View(model);
            }

            string? storedFileName = null;
            var request = new ReportIntakeRequestDto
            {
                InstitutionId = model.InstitutionId,
                SourceChannel = nameof(SourceTypes.WebForm),
                Subject = model.Subject,
                Comment = model.Comment,
                IsAnonymous = model.IsAnonymous,
                ContactEmail = model.ContactEmail
            };

            if (model.AttachmentFile is not null)
            {
                var stored = await _fileStorage.SaveAsync(model.AttachmentFile);
                if (!stored.Success)
                {
                    ModelState.AddModelError(nameof(model.AttachmentFile), stored.Error ?? "No se pudo guardar el adjunto.");
                    await LoadInstitutionsAsync();
                    return View(model);
                }

                storedFileName = stored.StoredFileName;
                request.AttachmentFileName = stored.OriginalFileName;
                request.AttachmentStoredFileName = stored.StoredFileName;
                request.AttachmentContentType = stored.ContentType;
                request.AttachmentSizeBytes = stored.SizeBytes;
            }

            var result = await _intake.CreateAsync(request);

            if (result.Outcome != ReportIntakeOutcome.Created)
            {
                // Evita dejar el archivo huérfano si el reporte no se llegó a guardar.
                if (storedFileName is not null)
                {
                    _fileStorage.Delete(storedFileName);
                }

                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(error.Key, error.Message);
                }

                if (result.Outcome == ReportIntakeOutcome.Duplicate)
                {
                    ModelState.AddModelError(string.Empty, "Ya existe un reporte con estos datos.");
                }
                else if (result.Errors.Count == 0)
                {
                    ModelState.AddModelError(string.Empty, "No se pudo registrar el reporte. Intenta de nuevo.");
                }

                await LoadInstitutionsAsync();
                return View(model);
            }

            TempData[ConfirmationCodeKey] = result.TrackingCode;
            return RedirectToAction(nameof(Confirmation));
        }

        [HttpGet]
        public IActionResult Confirmation()
        {
            if (TempData[ConfirmationCodeKey] is not string code)
            {
                return RedirectToAction("Index", "Home");
            }

            TempData.Keep(ConfirmationCodeKey);   // sobrevive si el usuario recarga la página
            ViewData["TrackingCode"] = code;
            return View();
        }

        [HttpGet]
        public IActionResult Track()
        {
            return View(new TrackReportViewModel());
        }

        [EnableRateLimiting("public")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Track(TrackReportViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            model.Result = await _tracking.GetByCodeAsync(model.TrackingCode);
            model.Searched = true;
            return View(model);
        }

        private async Task LoadInstitutionsAsync()
        {
            var institutions = await _institutions.GetAllListDto();

            ViewData["Institutions"] = institutions
                .Where(i => i.IsActive)
                .OrderBy(i => i.Name)
                .Select(i => new SelectListItem(i.Name, i.Id.ToString()))
                .ToList();
        }
    }
}