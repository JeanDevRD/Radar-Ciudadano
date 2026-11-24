using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using RadarCiudadano.Core.Domain.Interfaces;
using RadarCiudadano.Infraestructure.Persistence.Context;
using RadarCiudadano.Infraestructure.Persistence.Repositories;

namespace RadarCiudadano.Infraestructure.Persistence
{
    public static class ServiceConfiguration
    {
        public static void AddPersistenceServices(this IServiceCollection services, IConfiguration configuration)
        {
            var connection = configuration.GetConnectionString("DefaultConnection");

            #region Context

            services.AddDbContext<RadarCiudadanoContext>(
                (ServiceProvider, opt) => 
                {
                    opt.UseNpgsql(connection, 
                        m => m.MigrationsAssembly(typeof(RadarCiudadanoContext).Assembly.FullName));

                    #if DEBUG
                     opt.EnableSensitiveDataLogging();
                    #endif
                }, 
                contextLifetime: ServiceLifetime.Scoped,
                optionsLifetime: ServiceLifetime.Scoped
            );

            #endregion

            #region Repositories

            services.AddScoped<IAreaRepository, AreaRepository>();
            services.AddScoped<IReportRepository, ReportRepository>();
            services.AddScoped<ICategoryRepository, CategoryRepository>();
            services.AddScoped<IIncidentRepository, IncidentRepository>();
            services.AddScoped<IInstitutionRepository, InstitutionRepository>();
            services.AddScoped<IReportHistoryRepository, ReportHistoryRepository>();
            services.AddScoped<IReportRepository, ReportRepository>();
            services.AddScoped<ISourceConfigurationRepository, SourceConfigurationRepository>();
            services.AddScoped<IAuditLogRepository, AuditLogRepository>();

            #endregion

        }
    }
}
