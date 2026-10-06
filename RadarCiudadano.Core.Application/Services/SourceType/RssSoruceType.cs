using RadarCiudadano.Core.Domain.Common.Enums;

namespace RadarCiudadano.Core.Application.Services.SourceType
{
    public class RssSourceType : SourceTypeDefinitionBase
    {
        public override string Type => nameof(SourceTypes.Rss);
        public override string Label => "RSS";

        public override IReadOnlyList<SourceField> Fields { get; } =
        [
            new("feedUrl", "URL del feed", FieldKind.Url, Required: true, Placeholder: "https://sitio.gob.do/feed", Columns: 12),
            new("keywords", "Palabras clave", FieldKind.List, Help: "Opcional. Sepáralas con comas.", Columns: 12)
        ];
    }
}
