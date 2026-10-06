using RadarCiudadano.Core.Domain.Common.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace RadarCiudadano.Core.Application.Services.SourceType
{
    public class FacebookSourceType : SourceTypeDefinitionBase
    {
        public override string Type => nameof(SourceTypes.Facebook);
        public override string Label => "Facebook";

        public override IReadOnlyDictionary<string, object?> FixedParameters { get; } =
            new Dictionary<string, object?> { ["network"] = nameof(SourceTypes.Facebook) };

        public override IReadOnlyList<SourceField> Fields { get; } =
        [
            new("pageId", "ID de la página", Required: true, Columns: 4),
            new("pageAccessToken", "Token de acceso de página", FieldKind.Password, Required: true, Columns: 8)
        ];
    }
}
