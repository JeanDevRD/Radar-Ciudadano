using System;
using System.Collections.Generic;
using System.Text;

namespace RadarCiudadano.Core.Application.DTOs.FileStorage
{
     public record StoredFileContent(Stream Content, string ContentType, string FileName);
}
