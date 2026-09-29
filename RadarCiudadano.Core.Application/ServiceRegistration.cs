using Microsoft.Extensions.DependencyInjection;
using RadarCiudadano.Core.Application.Interfaces;
using RadarCiudadano.Core.Application.Services;

namespace RadarCiudadano.Core.Application
{
    public static class ServiceRegistration
    {
        public static void AddApplicationLayer(this IServiceCollection service)
        {
            // Usar un tipo definido en este ensamblado para registrar los mapas de AutoMapper
            service.AddAutoMapper(cfg => cfg.AddMaps(typeof(ServiceRegistration).Assembly));

            #region Services IOC
            service.AddTransient(typeof(IBaseServices<,>), typeof(BaseServices<,>));
            service.AddScoped<IAreaService, AreaService>();
            service.AddScoped<ICategoryService, CategoryService>();
            service.AddScoped<IIncidentService, IncidentService>();
            service.AddScoped<IInstitutionService, InstitutionService>();
            service.AddScoped<IReportHistoryService, ReportHistoryService>();
            service.AddScoped<IReportService, ReportService>();
            service.AddScoped<ISourceConfigurationService, SourceConfigurationService>();
            service.AddScoped<IAuditLogService, AuditLogService>();

            #endregion
        }
    }
}
