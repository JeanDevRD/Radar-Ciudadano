using RadarCiudadano.Core.Domain.Common.Enums;

namespace RadarCiudadano.Core.Application.Services.SourceType
{
    public class XSourceType : SourceTypeDefinitionBase
    {
        public override string Type => nameof(SourceTypes.X);
        public override string Label => "X";

        public override IReadOnlyDictionary<string, object?> FixedParameters { get; } =
            new Dictionary<string, object?> { ["network"] = nameof(SourceTypes.X) };

        public override IReadOnlyList<SourceField> Fields { get; } =
        [
            new("bearerToken", "Bearer token", FieldKind.Password, Required: true),
            new("query", "Consulta (cuenta o menciones)", Required: true, Placeholder: "@InstitucionRD")
        ];
    }
}
