using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using Moq.Protected;
using RadarCiudadano.Core.Domain.Settings;
using RadarCiudadano.Infrastructure.Shared.Services;
using System.Net;
using System.Text;
using Xunit;

namespace Radar_Ciudadano.Tests.Infrastructure;

public class GeminiAIProviderServiceTests
{
    private readonly Mock<ILogger<GeminiAIProviderService>> _loggerMock = new();

    private GeminiAIProviderService CreateService(HttpMessageHandler handler, GeminiSettings settings)
    {
        var httpClient = new HttpClient(handler);
        var options = Options.Create(settings);
        return new GeminiAIProviderService(httpClient, options, _loggerMock.Object);
    }

    [Fact]
    public async Task GenerateContentAsync_WhenFirstKeyFails429_FallsBackToSecondKey()
    {
        var settings = new GeminiSettings
        {
            ApiKey = "KEY_EXHAUSTED",
            FallbackApiKey = "KEY_BACKUP_VALID",
            Model = "gemini-3.5-flash",
            BaseUrl = "https://generativelanguage.googleapis.com/v1beta/models",
            TimeoutSeconds = 5
        };

        var handlerMock = new Mock<HttpMessageHandler>();

        var successJson = """
        {
            "candidates": [
                {
                    "content": {
                        "parts": [
                            { "text": "Clasificación exitosa desde clave de respaldo" }
                        ]
                    }
                }
            ]
        }
        """;

        // 1ra llamada con KEY_EXHAUSTED devuelve 429 TooManyRequests
        // 2da llamada con KEY_BACKUP_VALID devuelve 200 OK
        handlerMock
            .Protected()
            .SetupSequence<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(new HttpResponseMessage(HttpStatusCode.TooManyRequests)
            {
                Content = new StringContent("{\"error\": \"Quota exceeded\"}", Encoding.UTF8, "application/json")
            })
            .ReturnsAsync(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(successJson, Encoding.UTF8, "application/json")
            });

        var service = CreateService(handlerMock.Object, settings);

        var result = await service.GenerateContentAsync("Test prompt");

        Assert.Equal("Clasificación exitosa desde clave de respaldo", result);

        // Verifica que se intentaron exactamente 2 peticiones HTTP (clave 1 falló, clave 2 resolvió)
        handlerMock.Protected().Verify(
            "SendAsync",
            Times.Exactly(2),
            ItExpr.IsAny<HttpRequestMessage>(),
            ItExpr.IsAny<CancellationToken>());
    }

    [Fact]
    public async Task GenerateContentAsync_WhenAllKeysFail_ThrowsInvalidOperationException()
    {
        var settings = new GeminiSettings
        {
            ApiKey = "KEY_1",
            FallbackApiKey = "KEY_2",
            Model = "gemini-3.5-flash",
            BaseUrl = "https://generativelanguage.googleapis.com/v1beta/models",
            TimeoutSeconds = 5
        };

        var handlerMock = new Mock<HttpMessageHandler>();

        // Cada llamada devuelve un HttpResponseMessage nuevo con su propio contenido sin reusar instancias disposed
        handlerMock
            .Protected()
            .SetupSequence<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(new HttpResponseMessage(HttpStatusCode.TooManyRequests)
            {
                Content = new StringContent("{\"error\": \"Quota exceeded key 1\"}", Encoding.UTF8, "application/json")
            })
            .ReturnsAsync(new HttpResponseMessage(HttpStatusCode.TooManyRequests)
            {
                Content = new StringContent("{\"error\": \"Quota exceeded key 2\"}", Encoding.UTF8, "application/json")
            });

        var service = CreateService(handlerMock.Object, settings);

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.GenerateContentAsync("Test prompt"));

        handlerMock.Protected().Verify(
            "SendAsync",
            Times.Exactly(2),
            ItExpr.IsAny<HttpRequestMessage>(),
            ItExpr.IsAny<CancellationToken>());
    }

    [Fact]
    public async Task GenerateContentAsync_WhenNoApiKeyConfigured_ThrowsImmediately()
    {
        var settings = new GeminiSettings
        {
            ApiKey = "",
            FallbackApiKey = null,
            Model = "gemini-3.5-flash",
            BaseUrl = "https://generativelanguage.googleapis.com/v1beta/models"
        };

        var handlerMock = new Mock<HttpMessageHandler>();
        var service = CreateService(handlerMock.Object, settings);

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.GenerateContentAsync("Test prompt"));
    }
}
