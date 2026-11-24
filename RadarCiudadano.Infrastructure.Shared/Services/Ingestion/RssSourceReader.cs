using RadarCiudadano.Core.Application.DTOs.Ingestion;
using RadarCiudadano.Core.Application.Interfaces;
using RadarCiudadano.Core.Application.Services;
using RadarCiudadano.Core.Application.Services.Ingestion;
using RadarCiudadano.Core.Domain.Common.Enums;
using System.ServiceModel.Syndication;
using System.Text.RegularExpressions;
using System.Xml;

namespace RadarCiudadano.Infrastructure.Shared.Services.Ingestion
{
    // 4.3: noticias RSS/Atom que mencionan a la institución (nombre, siglas o palabras clave configuradas).
    public class RssSourceReader : ISourceReader
    {
        private const int MaxBytes = 5 * 1024 * 1024;
        private const int MaxItems = 50;
        private static readonly TimeSpan RegexTimeout = TimeSpan.FromSeconds(1);

        private readonly ISecretProtector _protector;
        private readonly HttpClient _http;

        public RssSourceReader(ISecretProtector protector, IHttpClientFactory httpFactory)
        {
            _protector = protector;
            _http = httpFactory.CreateClient(ConnectionTesterBase.HttpClientName);
        }

        public string Type => nameof(SourceTypes.Rss);

        public async Task<IReadOnlyList<IngestItem>> FetchAsync(SourceReadRequest request, CancellationToken ct)
        {
            var p = SourceParameters.Parse(request.ParametersJson, _protector);

            if (!Uri.TryCreate(p.Str("feedUrl"), UriKind.Absolute, out var uri)
                || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
            {
                throw new InvalidOperationException("La URL del feed no es válida.");
            }

            var feed = await LoadFeedAsync(uri, ct);

            var terms = new List<string> { request.InstitutionName };
            if (!string.IsNullOrWhiteSpace(request.InstitutionAcronym))
            {
                terms.Add(request.InstitutionAcronym);
            }
            terms.AddRange(p.List("keywords"));
            terms = terms.Select(t => t.Trim()).Where(t => t.Length >= 2).Distinct(StringComparer.OrdinalIgnoreCase).ToList();

            // Sin esto, la primera lectura traería años de noticias. Margen de 1 h por relojes y retrasos del feed.
            var since = (request.LastExecutionUtc ?? DateTime.UtcNow.AddDays(-7)).AddHours(-1);

            var items = new List<IngestItem>();

            foreach (var entry in feed.Items.Take(MaxItems))
            {
                if (entry.PublishDate != default && entry.PublishDate.UtcDateTime < since)
                {
                    continue;
                }

                var title = entry.Title?.Text?.Trim();
                var summary = HtmlText.ToPlain(entry.Summary?.Text ?? (entry.Content as TextSyndicationContent)?.Text);
                var text = string.Join(". ", new[] { title, summary }.Where(s => !string.IsNullOrWhiteSpace(s)));

                if (text.Length == 0 || !MentionsAny(text, terms))
                {
                    continue;
                }

                var link = entry.Links
                    .Select(l => l.Uri)
                    .FirstOrDefault(u => u is { IsAbsoluteUri: true } && (u.Scheme == Uri.UriSchemeHttp || u.Scheme == Uri.UriSchemeHttps))
                    ?.AbsoluteUri;

                var externalId = !string.IsNullOrWhiteSpace(entry.Id) ? entry.Id : link;
                if (string.IsNullOrWhiteSpace(externalId))
                {
                    continue;
                }

                items.Add(new IngestItem(externalId, title, text, link));
            }

            return items;
        }

        private async Task<SyndicationFeed> LoadFeedAsync(Uri uri, CancellationToken ct)
        {
            using var response = await _http.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead, ct);
            response.EnsureSuccessStatusCode();

            if (response.Content.Headers.ContentLength > MaxBytes)
            {
                throw new InvalidOperationException("El feed es demasiado grande.");
            }

            await using var network = await response.Content.ReadAsStreamAsync(ct);
            using var buffer = new MemoryStream();
            var chunk = new byte[81920];
            int read;

            while ((read = await network.ReadAsync(chunk, ct)) > 0)
            {
                if (buffer.Length + read > MaxBytes)
                {
                    throw new InvalidOperationException("El feed es demasiado grande.");
                }
                buffer.Write(chunk, 0, read);
            }

            buffer.Position = 0;

            // DTD prohibido y sin resolutor externo: evita XXE y expansión de entidades.
            var settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null };
            using var xml = XmlReader.Create(buffer, settings);

            return SyndicationFeed.Load(xml);
        }

        // Palabra completa, sin distinguir mayúsculas: "MAP" no debe coincidir con "mapa".
        private static bool MentionsAny(string text, List<string> terms) =>
            terms.Any(t => Regex.IsMatch(text, $@"(?<!\w){Regex.Escape(t)}(?!\w)",
                RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, RegexTimeout));
    }
}
