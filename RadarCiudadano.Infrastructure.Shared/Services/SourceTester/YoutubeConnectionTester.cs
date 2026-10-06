using Microsoft.Extensions.Logging;
using RadarCiudadano.Core.Application.DTOs.SourceConfiguration;
using RadarCiudadano.Core.Application.Interfaces;
using RadarCiudadano.Core.Application.Services;
using RadarCiudadano.Core.Domain.Common.Enums;
using System.Text.Json;

namespace RadarCiudadano.Infrastructure.Shared.Services.SourceTesters
{
    public class YouTubeConnectionTester : ConnectionTesterBase
    {
        private readonly HttpClient _http;

        public YouTubeConnectionTester(ISecretProtector protector, IHttpClientFactory httpFactory, ILogger<YouTubeConnectionTester> logger)
            : base(protector, logger)
        {
            _http = httpFactory.CreateClient(HttpClientName);
        }

        public override string Type => nameof(SourceTypes.YouTube);

        protected override async Task<SourceTestResultDto> ExecuteAsync(JsonElement p, CancellationToken ct)
        {
            var apiKey = Secret(p, "apiKey");
            if (apiKey is null)
            {
                return Fail("Falta la API Key.");
            }

            string? videoId = null;
            if (p.TryGetProperty("videoIds", out var ids) && ids.ValueKind == JsonValueKind.Array && ids.GetArrayLength() > 0)
            {
                videoId = ids[0].GetString();
            }

            var channelId = Str(p, "channelId");

            string url;
            if (!string.IsNullOrWhiteSpace(videoId))
            {
                url = $"https://www.googleapis.com/youtube/v3/videos?part=id&id={Uri.EscapeDataString(videoId)}";
            }
            else if (!string.IsNullOrWhiteSpace(channelId))
            {
                url = $"https://www.googleapis.com/youtube/v3/channels?part=id&id={Uri.EscapeDataString(channelId)}";
            }
            else
            {
                return Fail("Indica un ID de video o de canal.");
            }

            // La clave va en un header, no en la URL, para que no quede en los logs.
            using var request = new HttpRequestMessage(HttpMethod.Get, url);
            request.Headers.Add("x-goog-api-key", apiKey);
            using var response = await _http.SendAsync(request, ct);

            if (!response.IsSuccessStatusCode)
            {
                return Fail("La API Key no es válida, no tiene acceso a la YouTube Data API o agotó su cuota.");
            }

            using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
            var found = body.RootElement.TryGetProperty("items", out var items) && items.GetArrayLength() > 0;

            return found
                ? Ok("API Key válida y el video o canal existe.")
                : Fail("La API Key funciona, pero el video o canal indicado no existe.");
        }
    }
}