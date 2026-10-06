using System;
using System.Collections.Generic;
using System.Text;

namespace RadarCiudadano.Core.Application.DTOs.SourceConfiguration
{
    public record FieldErrorDto(string Key, string Message, bool IsParameter = false);
    
}
