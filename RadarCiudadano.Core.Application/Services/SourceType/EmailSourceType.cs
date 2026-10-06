using RadarCiudadano.Core.Domain.Common.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace RadarCiudadano.Core.Application.Services.SourceType
{
    public class EmailSourceType : SourceTypeDefinitionBase
    {
        public override string Type => nameof(SourceTypes.Email);
        public override string Label => "Correo (IMAP)";
        public override int MinFrequencyMinutes => 5;

        public override IReadOnlyList<SourceField> Fields { get; } =
        [
            new("host", "Servidor", Required: true, Placeholder: "imap.gmail.com", Columns: 8),
            new("port", "Puerto", FieldKind.Number, Required: true, DefaultValue: "993", Min: 1, Max: 65535, Columns: 4),
            new("username", "Usuario", Required: true),
            new("password", "Contraseña", FieldKind.Password, Required: true),
            new("folder", "Carpeta", Required: true, DefaultValue: "INBOX"),
            new("useSsl", "Usar SSL", FieldKind.Checkbox, DefaultValue: "true")
        ];
    }
}
