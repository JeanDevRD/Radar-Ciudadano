using Moq;
using Moq.Protected;
using RadarCiudadano.Core.Application.DTOs.Ingestion;
using RadarCiudadano.Core.Application.Interfaces;
using RadarCiudadano.Core.Application.Services;
using RadarCiudadano.Core.Domain.Common.Enums;
using RadarCiudadano.Infrastructure.Shared.Services.Ingestion;
using System.Net;
using System.Text;
using Xunit;

namespace Radar_Ciudadano.Tests.Infrastructure;

public class RssSourceReaderTests
{
    private readonly Mock<ISecretProtector> _protectorMock = new();
    private readonly Mock<IHttpClientFactory> _httpFactoryMock = new();

    public RssSourceReaderTests()
    {
        _protectorMock
            .Setup(p => p.Unprotect(It.IsAny<string>()))
            .Returns<string>(s => s);
    }

    private RssSourceReader CreateReader(HttpMessageHandler handler)
    {
        var httpClient = new HttpClient(handler);
        _httpFactoryMock
            .Setup(f => f.CreateClient(ConnectionTesterBase.HttpClientName))
            .Returns(httpClient);

        return new RssSourceReader(_protectorMock.Object, _httpFactoryMock.Object);
    }

    [Fact]
    public async Task FetchAsync_WhenUrlIsInvalid_ThrowsInvalidOperationException()
    {
        var handlerMock = new Mock<HttpMessageHandler>();
        var reader = CreateReader(handlerMock.Object);

        var request = new SourceReadRequest(
            SourceId: 1,
            InstitutionId: 1,
            InstitutionName: "Obras Públicas",
            InstitutionAcronym: "MOPC",
            ParametersJson: "{\"feedUrl\": \"not-a-valid-url\"}",
            LastExecutionUtc: null);

        await Assert.ThrowsAsync<InvalidOperationException>(() => reader.FetchAsync(request, CancellationToken.None));
    }

    [Fact]
    public async Task FetchAsync_FiltersArticles_MatchingInstitutionKeywordsOnly()
    {
        var rssXml = """
        <?xml version="1.0" encoding="utf-8"?>
        <rss version="2.0">
            <channel>
                <title>Noticias Nacionales</title>
                <link>https://noticias.do</link>
                <description>Feed de prueba</description>
                <item>
                    <title>Reportan hoyo en la avenida principal frente a MOPC</title>
                    <link>https://noticias.do/noticia-1</link>
                    <description>Ciudadanos reclaman reparación urgente a las brigadas de MOPC.</description>
                    <guid>noticia-1</guid>
                    <pubDate>Mon, 20 Nov 2026 12:00:00 GMT</pubDate>
                </item>
                <item>
                    <title>Torneo local de béisbol inicia este fin de semana</title>
                    <link>https://noticias.do/noticia-2</link>
                    <description>Equipos juveniles se preparan para la inauguración.</description>
                    <guid>noticia-2</guid>
                    <pubDate>Mon, 20 Nov 2026 13:00:00 GMT</pubDate>
                </item>
            </channel>
        </rss>
        """;

        var handlerMock = new Mock<HttpMessageHandler>();
        handlerMock
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(rssXml, Encoding.UTF8, "application/rss+xml")
            });

        var reader = CreateReader(handlerMock.Object);

        var request = new SourceReadRequest(
            SourceId: 1,
            InstitutionId: 1,
            InstitutionName: "Ministerio de Obras Públicas",
            InstitutionAcronym: "MOPC",
            ParametersJson: "{\"feedUrl\": \"https://noticias.do/feed.xml\", \"keywords\": [\"bache\"]}",
            LastExecutionUtc: null);

        var items = await reader.FetchAsync(request, CancellationToken.None);

        // Solo debe haber extraído la noticia que menciona a MOPC, ignorando la noticia deportiva
        Assert.Single(items);
        Assert.Equal("noticia-1", items[0].ExternalId);
        Assert.Contains("frente a MOPC", items[0].Subject);
        Assert.Equal("https://noticias.do/noticia-1", items[0].SourceUrl);
    }
}
