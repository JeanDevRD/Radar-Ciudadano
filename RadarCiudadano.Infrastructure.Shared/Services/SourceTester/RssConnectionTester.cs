using Microsoft.Extensions.Logging;
using RadarCiudadano.Core.Application.DTOs.SourceConfiguration;
using RadarCiudadano.Core.Application.Interfaces;
using RadarCiudadano.Core.Application.Services;
using RadarCiudadano.Core.Domain.Common.Enums;
using System.Text.Json;
using System.Xml;
using System.Xml.Linq;

namespace RadarCiudadano.Infrastructure.Shared.Services.SourceTesters
{
    public class RssConnectionTester : ConnectionTesterBase
    {
        private readonly HttpClient _http;

        public RssConnectionTester(ISecretProtector protector, IHttpClientFactory httpFactory, ILogger<RssConnectionTester> logger)
            : base(protector, logger)
        {
            _http = httpFactory.CreateClient(HttpClientName);
        }

        public override string Type => nameof(SourceTypes.Rss);

        protected override async Task<SourceTestResultDto> ExecuteAsync(JsonElement p, CancellationToken ct)
        {
            if (!Uri.TryCreate(Str(p, "feedUrl"), UriKind.Absolute, out var uri)
                || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
            {
                return Fail("La URL del feed no es válida.");
            }

            using var response = await _http.GetAsync(uri, ct);

            if (!response.IsSuccessStatusCode)
            {
                return Fail($"El servidor respondió con código {(int)response.StatusCode}.");
            }

            try
            {
                var xml = await response.Content.ReadAsStringAsync(ct);
                var root = XDocument.Parse(xml).Root?.Name.LocalName.ToLowerInvariant();

                return root is "rss" or "feed" or "rdf"
                    ? Ok("El feed es válido.")
                    : Fail("La URL responde, pero no parece un feed RSS o Atom.");
            }
            catch (XmlException)
            {
                return Fail("La URL responde, pero el contenido no es un feed válido.");
            }
        }
    }
}