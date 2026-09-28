using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using RadarCiudadano.Core.Application.Interfaces;
using RadarCiudadano.Core.Domain.Settings;
using RadarCiudadano.Infrastructure.Shared.Services;

namespace RadarCiudadano.Infrastructure.Shared
{
    public static class ServiceRegistration
    {
        public static void AddSharedLayer(this IServiceCollection services, IConfiguration confi)
        {
            #region Configurations
            //services.Configure<MailSettings>(confi.GetSection("MailSettings"));
            //services.Configure<GeminiSettings>(confi.GetSection("AiSettings"));
            //services.Configure<AppSettings>(confi.GetSection("AppSettings"));

            #endregion

            #region Services
            services.AddScoped<IEmailService, EmailService>();
            //services.AddHttpClient<IAiProviderService, GeminiAiProviderService>();
            #endregion
        }
    }
}
