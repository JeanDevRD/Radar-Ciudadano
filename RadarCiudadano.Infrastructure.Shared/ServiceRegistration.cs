using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using RadarCiudadano.Core.Application.Interfaces;
using RadarCiudadano.Core.Application.Services;
using RadarCiudadano.Core.Application.Services.Ingestion;
using RadarCiudadano.Core.Domain.Settings;
using RadarCiudadano.Infrastructure.Shared.Services;
using RadarCiudadano.Infrastructure.Shared.Services.Ingestion;
using RadarCiudadano.Infrastructure.Shared.Services.SourceTesters;

namespace RadarCiudadano.Infrastructure.Shared
{
    public static class ServiceRegistration
    {
        public static void AddSharedLayer(this IServiceCollection services, IConfiguration confi)
        {
            #region Configurations
            services.Configure<MailSettings>(confi.GetSection("MailSettings"));
            services.Configure<GeminiSettings>(confi.GetSection("AiSettings"));
            services.Configure<AppSettings>(confi.GetSection("AppSettings"));
            #endregion

            #region Services
            services.AddScoped<IEmailService, EmailService>();
            services.AddHttpClient<IAiProviderService, GeminiAIProviderService>();
            services.AddScoped<INotificationService, NotificationService>();
            services.Configure<FileStorageSettings>(confi.GetSection("FileStorage"));
            services.AddScoped<IFileStorageService, LocalFileStorageService>();

            // Cifrado de credenciales de las fuentes de ingesta.
            services.AddSingleton<ISecretProtector, SecretProtector>();

            services.AddHttpClient(ConnectionTesterBase.HttpClientName, client =>
            {
                client.Timeout = TimeSpan.FromSeconds(15);
                client.DefaultRequestHeaders.UserAgent.ParseAdd("RadarCiudadano/1.0");
            });

            // Probadores de conexión: uno por tipo de fuente.
            services.AddTransient<ISourceConnectionTester, ImapConnectionTester>();
            services.AddTransient<ISourceConnectionTester, RssConnectionTester>();
            services.AddTransient<ISourceConnectionTester, YouTubeConnectionTester>();
            services.AddTransient<ISourceConnectionTester, FacebookConnectionTester>();
            services.AddTransient<ISourceConnectionTester, XConnectionTester>();

            // Ingesta automática (Módulo 4)
            services.AddTransient<ISourceReader, ImapSourceReader>();
            services.AddTransient<ISourceReader, RssSourceReader>();
            services.AddTransient<YouTubeConnector>();
            services.AddTransient<FacebookConnector>();
            services.AddTransient<XConnector>();
            services.AddTransient<ISourceReader>(sp => new SocialSourceReader(sp.GetRequiredService<YouTubeConnector>()));
            services.AddTransient<ISourceReader>(sp => new SocialSourceReader(sp.GetRequiredService<FacebookConnector>()));
            services.AddTransient<ISourceReader>(sp => new SocialSourceReader(sp.GetRequiredService<XConnector>()));

            #endregion
        }
    }
}
