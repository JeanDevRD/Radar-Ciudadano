using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RadarCiudadano.Core.Application.Interfaces;
using RadarCiudadano.Core.Application.Services;

namespace RadarCiudadano.WebApp.Controllers
{
    // El adjunto vive fuera de wwwroot: esta es la única forma de descargarlo (RN-07).
    [Authorize(Roles = "Administrator,Manager")]
    public class AttachmentsController : Controller
    {
        private readonly IAccountServiceForWebApp _accountService;
        private readonly IReportQueryService _queryService;
        private readonly IFileStorageService _fileStorage;
        private readonly IAuditLogService _audit;
        private readonly ILogger<AttachmentsController> _logger;

        public AttachmentsController(
            IAccountServiceForWebApp accountService,
            IReportQueryService queryService,
            IFileStorageService fileStorage,
            IAuditLogService audit,
            ILogger<AttachmentsController> logger)
        {
            _accountService = accountService;
            _queryService = queryService;
            _fileStorage = fileStorage;
            _audit = audit;
            _logger = logger;
        }

        [HttpGet]
        public async Task<IActionResult> Download(int reportId)
        {
            var currentUser = await _accountService.GetCurrentUserAsync();
            if (currentUser?.InstitucionId is null)
            {
                return Forbid();
            }

            // Reporte de otra institución, borrado o sin adjunto: se trata igual que si no existiera.
            var attachment = await _queryService.GetAttachmentAsync(reportId, currentUser.InstitucionId.Value);
            if (attachment is null)
            {
                return NotFound();
            }

            var file = await _fileStorage.GetAsync(attachment.StoredFileName);
            if (file is null)
            {
                return NotFound();
            }

            try
            {
                await _audit.LogAsync("Descarga de adjunto", "Report", reportId.ToString(), $"Archivo: {attachment.FileName}");
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "No se pudo registrar la auditoría de la descarga del reporte {ReportId}.", reportId);
            }

            // Siempre como descarga y sin que el navegador adivine el tipo del contenido.
            Response.Headers["X-Content-Type-Options"] = "nosniff";
            return File(file.Content, file.ContentType, attachment.FileName);
        }
    }
}