using RadarCiudadano.Core.Application.DTOs.SourceConfiguration;
using RadarCiudadano.Core.Domain.Common.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace RadarCiudadano.Core.Application.Services.SourceType
{
    public class YoutubeSourceType : SourceTypeDefinitionBase
    {
        public override string Type => nameof(SourceTypes.YouTube);
        public override string Label => "YouTube";

        public override IReadOnlyDictionary<string, object?> FixedParameters { get; } =
            new Dictionary<string, object?> { ["network"] = nameof(SourceTypes.YouTube) };

        public override IReadOnlyList<SourceField> Fields { get; } =
        [
            new("apiKey", "API Key", FieldKind.Password, Required: true, Columns: 8),
            new("maxPerRun", "Máximo por ejecución", FieldKind.Number, Required: true, DefaultValue: "50", Min: 1, Max: 100, Columns: 4),
            new("videoIds", "IDs de videos", FieldKind.List, Help: "Sepáralos con comas.", Columns: 6),
            new("channelId", "ID del canal", Help: "Indica videos, un canal, o ambos.", Columns: 6)
        ];

        public override IEnumerable<FieldErrorDto> ValidateRules(IReadOnlyDictionary<string, string?> values)
        {
            var hasVideos = !string.IsNullOrWhiteSpace(values.GetValueOrDefault("videoIds"));
            var hasChannel = !string.IsNullOrWhiteSpace(values.GetValueOrDefault("channelId"));

            if (!hasVideos && !hasChannel)
            {
                yield return new FieldErrorDto("videoIds", "Indica al menos un ID de video o un ID de canal.", IsParameter: true);
            }
        }
    }
}
