using RadarCiudadano.Core.Application.DTOs.Ai;
using System;
using System.Collections.Generic;
using System.Text;

namespace RadarCiudadano.Core.Application.Interfaces
{
    public interface IAiClassifier
    {
        Task<AiClassificationResult> ClassifyAsync(AiClassificationRequest request, CancellationToken cancellationToken = default);
    }
}
