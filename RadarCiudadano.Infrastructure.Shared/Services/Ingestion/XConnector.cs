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
    // 4.7: menciones recientes (API v2, search/recent). Requiere un plan de la API de X que permita buscar.
    public class XConnector : ISocialConnector
    {
        private const int MaxResults = 50;   // la API acepta de 10 a 100

        private readonly ISecretProtector _protector;
        private readonly HttpClient _http;

        public XConnector(ISecretProtector protector, IHttpClientFactory httpFactory)
        {
            _protector = protector;
            _http = httpFactory.CreateClient(ConnectionTesterBase.HttpClientName);
        }

        public string Type => nameof(SourceTypes.X);

        public async Task<IReadOnlyList<SocialComment>> FetchCommentsAsync(SourceReadRequest request, CancellationToken ct)
        {
            var p = SourceParameters.Parse(request.ParametersJson, _protector);
            var token = p.Secret("bearerToken");
            var query = p.Str("query");

            if (token is null || string.IsNullOrWhiteSpace(query))
            {
                throw new InvalidOperationException("Faltan datos de conexión de X.");
            }

            var since = (request.LastExecutionUtc ?? DateTime.UtcNow.AddDays(-7)).AddMinutes(-5);

            var url = "https://api.x.com/2/tweets/search/recent"
                      + $"?max_results={MaxResults}&tweet.fields=created_at"
                      + $"&query={Uri.EscapeDataString($"({query}) -is:retweet")}";

            // La búsqueda "reciente" solo llega 7 días atrás; start_time fuera de ese rango da error.
            if (since > DateTime.UtcNow.AddDays(-6))
            {
                url += "&start_time=" + since.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);
            }

            using var message = new HttpRequestMessage(HttpMethod.Get, url);
            message.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            using var response = await _http.SendAsync(message, ct);

            if (!response.IsSuccessStatusCode)
            {
                throw new InvalidOperationException((int)response.StatusCode switch
                {
                    401 => "El bearer token de X no es válido.",
                    403 => "Tu plan de la API de X no permite esta búsqueda.",
                    429 => "Se alcanzó el límite de la API de X.",
                    var code => $"La API de X respondió {code}."
                });
            }

            using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
            var results = new List<SocialComment>();

            if (!doc.RootElement.TryGetProperty("data", out var items))
            {
                return results;   // sin resultados
            }

            foreach (var item in items.EnumerateArray())
            {
                var id = item.GetProperty("id").GetString();
                var text = item.TryGetProperty("text", out var t) ? t.GetString() : null;

                if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(text))
                {
                    continue;
                }

                var published = item.TryGetProperty("created_at", out var c) && c.TryGetDateTime(out var d)
                    ? d.ToUniversalTime()
                    : DateTime.UtcNow;

                // No se solicita author_id: no se guarda quién escribió.
                results.Add(new SocialComment($"x:{id}", text, $"https://x.com/i/web/status/{id}", published));
            }

            return results;
        }
    }
}
