using RadarCiudadano.Core.Application.DTOs.Ingestion;
using RadarCiudadano.Core.Application.Interfaces;
using RadarCiudadano.Core.Application.Services;
using RadarCiudadano.Core.Application.Services.Ingestion;
using RadarCiudadano.Core.Domain.Common.Enums;
using System.Globalization;
using System.Net.Http.Headers;
using System.Text.Json;

namespace RadarCiudadano.Infrastructure.Shared.Services.Ingestion
{
    // 4.6: comentarios de las publicaciones recientes de una página (Graph API).
    public class FacebookConnector : ISocialConnector
    {
        private const string Graph = "https://graph.facebook.com";
        private const int RecentPosts = 10;
        private const int MaxComments = 50;

        private readonly ISecretProtector _protector;
        private readonly HttpClient _http;

        public FacebookConnector(ISecretProtector protector, IHttpClientFactory httpFactory)
        {
            _protector = protector;
            _http = httpFactory.CreateClient(ConnectionTesterBase.HttpClientName);
        }

        public string Type => nameof(SourceTypes.Facebook);

        public async Task<IReadOnlyList<SocialComment>> FetchCommentsAsync(SourceReadRequest request, CancellationToken ct)
        {
            var p = SourceParameters.Parse(request.ParametersJson, _protector);
            var pageId = p.Str("pageId");
            var token = p.Secret("pageAccessToken");

            if (pageId is null || token is null)
            {
                throw new InvalidOperationException("Faltan datos de conexión de Facebook.");
            }

            var since = (request.LastExecutionUtc ?? DateTime.UtcNow.AddDays(-7)).AddMinutes(-5);

            var posts = await GetAsync(
                $"{Graph}/{Uri.EscapeDataString(pageId)}/posts?fields=id,permalink_url,created_time&limit={RecentPosts}", token, ct);

            var results = new List<SocialComment>();

            if (!posts.RootElement.TryGetProperty("data", out var postItems))
            {
                return results;
            }

            foreach (var post in postItems.EnumerateArray())
            {
                if (results.Count >= MaxComments)
                {
                    break;
                }

                var postId = post.GetProperty("id").GetString();
                if (string.IsNullOrWhiteSpace(postId))
                {
                    continue;
                }

                var postLink = post.TryGetProperty("permalink_url", out var pl) ? pl.GetString() : null;

                using var comments = await GetAsync(
                    $"{Graph}/{Uri.EscapeDataString(postId)}/comments?fields=id,message,created_time,permalink_url&order=reverse_chronological&limit={MaxComments - results.Count}",
                    token, ct);

                if (!comments.RootElement.TryGetProperty("data", out var commentItems))
                {
                    continue;
                }

                foreach (var comment in commentItems.EnumerateArray())
                {
                    var published = ParseDate(comment.TryGetProperty("created_time", out var ct1) ? ct1.GetString() : null);
                    if (published is null || published < since)
                    {
                        break;   // reverse_chronological: lo que sigue es más viejo
                    }

                    var text = comment.TryGetProperty("message", out var m) ? m.GetString() : null;
                    var id = comment.TryGetProperty("id", out var i) ? i.GetString() : null;
                    if (string.IsNullOrWhiteSpace(text) || string.IsNullOrWhiteSpace(id))
                    {
                        continue;
                    }

                    var link = comment.TryGetProperty("permalink_url", out var cl) ? cl.GetString() : postLink;

                    // No se pide ni se guarda el campo "from" (nombre del autor).
                    results.Add(new SocialComment($"fb:{id}", text, link, published.Value));
                }
            }

            posts.Dispose();
            return results;
        }

        private async Task<JsonDocument> GetAsync(string url, string token, CancellationToken ct)
        {
            using var message = new HttpRequestMessage(HttpMethod.Get, url);
            message.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            using var response = await _http.SendAsync(message, ct);

            if (!response.IsSuccessStatusCode)
            {
                throw new InvalidOperationException(
                    $"Facebook respondió {(int)response.StatusCode}. Revisa el token de la página y sus permisos.");
            }

            return JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
        }

        // Graph devuelve "2026-11-20T10:00:00+0000" (sin dos puntos en el offset).
        private static DateTime? ParseDate(string? value) =>
            DateTimeOffset.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var parsed)
                ? parsed.UtcDateTime
                : null;
    }
}
