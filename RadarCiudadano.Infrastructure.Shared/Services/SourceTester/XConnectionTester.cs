using Microsoft.Extensions.Logging;
using RadarCiudadano.Core.Application.DTOs.SourceConfiguration;
using RadarCiudadano.Core.Application.Interfaces;
using RadarCiudadano.Core.Application.Services;
using RadarCiudadano.Core.Domain.Common.Enums;
using System.Net.Http.Headers;
using System.Text.Json;

namespace RadarCiudadano.Infrastructure.Shared.Services.SourceTesters
{
    public class XConnectionTester : ConnectionTesterBase
    {
        private readonly HttpClient _http;

        public XConnectionTester(ISecretProtector protector, IHttpClientFactory httpFactory, ILogger<XConnectionTester> logger)
            : base(protector, logger)
        {
            _http = httpFactory.CreateClient(HttpClientName);
        }

        public override string Type => nameof(SourceTypes.X);

        protected override async Task<SourceTestResultDto> ExecuteAsync(JsonElement p, CancellationToken ct)
        {
            var token = Secret(p, "bearerToken");
            var query = Str(p, "query");

            if (token is null || query is null)
            {
                return Fail("Faltan datos de conexión.");
            }

            using var request = new HttpRequestMessage(HttpMethod.Get,
                $"https://api.x.com/2/tweets/search/recent?max_results=10&query={Uri.EscapeDataString(query)}");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            using var response = await _http.SendAsync(request, ct);

            return (int)response.StatusCode switch
            {
                >= 200 and < 300 => Ok("Bearer token válido."),
                401 => Fail("El bearer token no es válido."),
                403 => Fail("El token es válido, pero tu plan de la API de X no permite esta consulta."),
                429 => Fail("Se alcanzó el límite de peticiones de la API. Intenta más tarde."),
                var code => Fail($"La API respondió con código {code}.")
            };
        }
    }
}