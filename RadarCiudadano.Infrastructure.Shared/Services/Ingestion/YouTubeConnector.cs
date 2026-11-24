using RadarCiudadano.Core.Application.DTOs.Ingestion;
using RadarCiudadano.Core.Application.Interfaces;
using RadarCiudadano.Core.Application.Services;
using RadarCiudadano.Core.Application.Services.Ingestion;
using RadarCiudadano.Core.Domain.Common.Enums;
using System.Text.Json;

namespace RadarCiudadano.Infrastructure.Shared.Services.Ingestion
{
    // 4.5: comentarios de videos y/o de un canal (YouTube Data API v3, commentThreads.list).
    public class YouTubeConnector : ISocialConnector
    {
        private const string Endpoint = "https://www.googleapis.com/youtube/v3/commentThreads";

        private readonly ISecretProtector _protector;
        private readonly HttpClient _http;

        public YouTubeConnector(ISecretProtector protector, IHttpClientFactory httpFactory)
        {
            _protector = protector;
            _http = httpFactory.CreateClient(ConnectionTesterBase.HttpClientName);
        }

        public string Type => nameof(SourceTypes.YouTube);

        public async Task<IReadOnlyList<SocialComment>> FetchCommentsAsync(SourceReadRequest request, CancellationToken ct)
        {
            var p = SourceParameters.Parse(request.ParametersJson, _protector);
            var apiKey = p.Secret("apiKey") ?? throw new InvalidOperationException("Falta la API Key de YouTube.");

            var max = Math.Clamp(p.Int("maxPerRun") ?? 50, 1, 100);
            var since = (request.LastExecutionUtc ?? DateTime.UtcNow.AddDays(-7)).AddMinutes(-5);

            var filters = p.List("videoIds").Select(v => $"videoId={Uri.EscapeDataString(v)}").ToList();
            var channelId = p.Str("channelId");
            if (!string.IsNullOrWhiteSpace(channelId))
            {
                filters.Add($"allThreadsRelatedToChannelId={Uri.EscapeDataString(channelId)}");
            }

            var results = new List<SocialComment>();

            foreach (var filter in filters)
            {
                if (results.Count >= max)
                {
                    break;
                }

                var url = $"{Endpoint}?part=snippet&{filter}&order=time&textFormat=plainText&maxResults={Math.Min(100, max - results.Count)}";

                // La clave va en un header, no en la URL, para que no quede en los logs.
                using var message = new HttpRequestMessage(HttpMethod.Get, url);
                message.Headers.Add("x-goog-api-key", apiKey);
                using var response = await _http.SendAsync(message, ct);
                var body = await response.Content.ReadAsStringAsync(ct);

                if (!response.IsSuccessStatusCode)
                {
                    if (body.Contains("commentsDisabled", StringComparison.OrdinalIgnoreCase))
                    {
                        continue;   // un video con comentarios desactivados no debe frenar a los demás
                    }

                    throw new InvalidOperationException(
                        $"YouTube respondió {(int)response.StatusCode}. Revisa la API Key, el ID o la cuota diaria.");
                }

                using var doc = JsonDocument.Parse(body);
                if (!doc.RootElement.TryGetProperty("items", out var items))
                {
                    continue;
                }

                foreach (var item in items.EnumerateArray())
                {
                    var top = item.GetProperty("snippet").GetProperty("topLevelComment");
                    var snippet = top.GetProperty("snippet");

                    var published = snippet.GetProperty("publishedAt").GetDateTime().ToUniversalTime();
                    if (published < since)
                    {
                        break;   // viene ordenado por fecha: lo que sigue es más viejo
                    }

                    var text = snippet.TryGetProperty("textDisplay", out var t) ? t.GetString() : null;
                    var id = top.GetProperty("id").GetString();
                    if (string.IsNullOrWhiteSpace(text) || string.IsNullOrWhiteSpace(id))
                    {
                        continue;
                    }

                    var videoId = snippet.TryGetProperty("videoId", out var v) ? v.GetString() : null;
                    var link = videoId is null ? null : $"https://www.youtube.com/watch?v={videoId}&lc={id}";

                    // El autor (authorDisplayName, authorChannelId...) no se lee ni se guarda.
                    results.Add(new SocialComment($"yt:{id}", text, link, published));
                }
            }

            return results;
        }
    }
}
