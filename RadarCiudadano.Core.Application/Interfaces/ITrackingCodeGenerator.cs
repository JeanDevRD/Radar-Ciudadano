using System;
using System.Collections.Generic;
using System.Text;

namespace RadarCiudadano.Core.Application.Interfaces
{
    public interface ITrackingCodeGenerator
    {
        Task<string> GenerateAsync();
    }
}
