using RadarCiudadano.Core.Application.DTOs.Ai;
using System;
using System.Collections.Generic;
using System.Text;

namespace RadarCiudadano.Core.Application.Interfaces
{
    public interface IPromptBuilder
    {
        string Build(AiClassificationRequest request);
    }
}
