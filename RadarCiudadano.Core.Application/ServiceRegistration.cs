using Microsoft.Extensions.DependencyInjection;
using RadarCiudadano.Core.Application.Interfaces;
using RadarCiudadano.Core.Application.Services;
using RadarCiudadano.Core.Application.Services.AiPrompt;
using RadarCiudadano.Core.Application.Services.Ingestion;
using RadarCiudadano.Core.Application.Services.SourceType;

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
            service.AddSingleton<ISourceTypeDefinition, EmailSourceType>();
            service.AddSingleton<ISourceTypeDefinition, RssSourceType>();
            service.AddSingleton<ISourceTypeDefinition, YoutubeSourceType>();
            service.AddSingleton<ISourceTypeDefinition, FacebookSourceType>();
            service.AddSingleton<ISourceTypeDefinition, XSourceType>();
            service.AddSingleton<ISourceTypeCatalog, SourceTypeCatalog>();
            service.AddScoped<ISourceParametersSerializer, SourceParametersSerializer>();
            service.AddScoped<ISourceInputValidator, SourceInputValidator>();
            service.AddSingleton<IPromptBuilder, PromptBuilder>();
            service.AddScoped<IAiClassifier, AiClassifier>();
            service.AddScoped<ITrackingCodeGenerator, TrackingCodeGenerator>();
            service.AddScoped<IReportIntakeService, ReportIntakeService>();
            service.AddScoped<IIncidentQuery, IncidentQuery>();
            service.AddScoped<IAiClassificationContextFactory, AiClassificationContextFactory>();
            service.AddScoped<IReportTrackingService, ReportTrackingService>();
            service.AddScoped<IReportQueryService, ReportQueryService>();
            service.AddScoped<IReportWorkflowService, ReportWorkflowService>();
            service.AddScoped<IIncidentWorkflowService, IncidentWorkflowService>();
            service.AddScoped<IIncidentQueryService, IncidentQueryService>();
            service.AddScoped<ISourceIngestionService, SourceIngestionService>();
            service.AddScoped<IDashboardService, DashboardService>();

            #endregion
        }

        // Los jobs en segundo plano solo deben correr en un proceso (el MVC), no en instancias paralelas como la Web API.
        public static void AddBackgroundJobs(this IServiceCollection service)
        {
            service.AddHostedService<AiRetryJob>();
            service.AddHostedService<SourceIngestionJob>();
        }
    }
}
