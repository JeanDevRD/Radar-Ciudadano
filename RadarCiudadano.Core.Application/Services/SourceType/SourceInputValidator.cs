using RadarCiudadano.Core.Application.DTOs.SourceConfiguration;
using RadarCiudadano.Core.Application.Interfaces;
using RadarCiudadano.Core.Domain.Common.Enums;
using RadarCiudadano.Core.Domain.Interfaces;
using System;
using System.Collections.Generic;
using System.Text;

namespace RadarCiudadano.Core.Application.Services.SourceType
{
    public class SourceInputValidator : ISourceInputValidator
    {
        private const int MaxValueLength = 2000;

        public List<FieldErrorDto> ValidateFrequency(ISourceTypeDefinition type, int minutes)
        {
            var errors = new List<FieldErrorDto>();

            if (minutes < type.MinFrequencyMinutes)
            {
                errors.Add(new FieldErrorDto(
                    "ExtractionFrequencyMinutes",
                    $"La frecuencia mínima para {type.Label} es de {type.MinFrequencyMinutes} minutos."));
            }

            return errors;
        }

        public List<FieldErrorDto> ValidateParameters(ISourceTypeDefinition type, IReadOnlyDictionary<string, string?> values, bool isNew)
        {
            var errors = new List<FieldErrorDto>();

            foreach (var field in type.Fields)
            {
                var value = values.GetValueOrDefault(field.Key)?.Trim();

                if (string.IsNullOrEmpty(value))
                {
                    // Al editar, un secreto vacío significa "conservar el guardado".
                    var keepsStoredSecret = field.Kind == FieldKind.Password && !isNew;

                    if (field.Required && field.Kind != FieldKind.Checkbox && !keepsStoredSecret)
                    {
                        errors.Add(Error(field, $"El campo \"{field.Label}\" es obligatorio."));
                    }

                    continue;
                }

                if (value.Length > MaxValueLength)
                {
                    errors.Add(Error(field, $"El campo \"{field.Label}\" es demasiado largo."));
                    continue;
                }

                switch (field.Kind)
                {
                    case FieldKind.Number:
                        if (!int.TryParse(value, out var number) || number < (field.Min ?? int.MinValue) || number > (field.Max ?? int.MaxValue))
                        {
                            var range = field.Min is not null && field.Max is not null ? $" entre {field.Min} y {field.Max}" : "";
                            errors.Add(Error(field, $"\"{field.Label}\" debe ser un número{range}."));
                        }
                        break;

                    case FieldKind.Url:
                        if (!Uri.TryCreate(value, UriKind.Absolute, out var uri)
                            || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
                        {
                            errors.Add(Error(field, $"\"{field.Label}\" debe ser una URL válida (http o https)."));
                        }
                        break;
                }
            }

            errors.AddRange(type.ValidateRules(values));

            return errors;
        }

        private static FieldErrorDto Error(SourceField field, string message) =>
            new(field.Key, message, IsParameter: true);
    }
}

