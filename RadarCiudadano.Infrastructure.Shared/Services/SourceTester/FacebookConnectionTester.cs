using Microsoft.Extensions.Logging;
using RadarCiudadano.Core.Application.DTOs.SourceConfiguration;
using RadarCiudadano.Core.Application.Interfaces;
using RadarCiudadano.Core.Application.Services;
using RadarCiudadano.Core.Domain.Common.Enums;
using System.Net.Http.Headers;
using System.Text.Json;

namespace RadarCiudadano.Infrastructure.Shared.Services.SourceTesters
{
    public class FacebookConnectionTester : ConnectionTesterBase
    {
        private readonly HttpClient _http;

        public FacebookConnectionTester(ISecretProtector protector, IHttpClientFactory httpFactory, ILogger<FacebookConnectionTester> logger)
            : base(protector, logger)
        {
            _http = httpFactory.CreateClient(HttpClientName);
        }

        public override string Type => nameof(SourceTypes.Facebook);

        protected override async Task<SourceTestResultDto> ExecuteAsync(JsonElement p, CancellationToken ct)
        {
            var pageId = Str(p, "pageId");
            var token = Secret(p, "pageAccessToken");

            if (pageId is null || token is null)
            {
                return Fail("Faltan datos de conexión.");
            }

            using var request = new HttpRequestMessage(HttpMethod.Get,
                $"https://graph.facebook.com/{Uri.EscapeDataString(pageId)}?fields=id,name");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            using var response = await _http.SendAsync(request, ct);

            if (!response.IsSuccessStatusCode)
            {
                return Fail("El token o el ID de página no son válidos, o faltan permisos.");
            }

            using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
            var name = Str(body.RootElement, "name");

            return Ok(name is null ? "Conexión exitosa." : $"Conexión exitosa con la página \"{name}\".");
        }
    }
}