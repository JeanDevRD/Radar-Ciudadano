using System;
using System.Collections.Generic;
using System.Text;

namespace RadarCiudadano.Core.Domain.Common.Enums
{
    public enum FieldKind
    {
        Text,
        Password,   // secreto: se cifra y nunca vuelve a la pantalla
        Number,
        Url,
        Checkbox,
        List        // texto separado por comas; se guarda como arreglo
    }

    // Describe un campo del formulario de un tipo de fuente. Key es también la clave en ParametersJson.
    public record SourceField(
        string Key,
        string Label,
        FieldKind Kind = FieldKind.Text,
        bool Required = false,
        string? Placeholder = null,
        string? Help = null,
        string? DefaultValue = null,
        int? Min = null,
        int? Max = null,
        int Columns = 6);
}
