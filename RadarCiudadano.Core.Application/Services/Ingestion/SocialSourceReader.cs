using RadarCiudadano.Core.Application.DTOs.Ingestion;
using RadarCiudadano.Core.Application.Interfaces;

namespace RadarCiudadano.Core.Application.Services.Ingestion
{
    // Adaptador: convierte un ISocialConnector en un ISourceReader.
    public class SocialSourceReader : ISourceReader
    {
        private readonly ISocialConnector _connector;

        public SocialSourceReader(ISocialConnector connector)
        {
            _connector = connector;
        }

        public string Type => _connector.Type;

        public async Task<IReadOnlyList<IngestItem>> FetchAsync(SourceReadRequest request, CancellationToken ct)
        {
            var comments = await _connector.FetchCommentsAsync(request, ct);

            return comments
                .OrderBy(c => c.PublishedAtUtc)   // los más viejos primero
                .Select(c => new IngestItem(c.ExternalId, null, c.Text, c.Url))
                .ToList();
        }
    }
}
