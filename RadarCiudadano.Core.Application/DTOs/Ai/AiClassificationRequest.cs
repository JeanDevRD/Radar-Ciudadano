using System;
using System.Collections.Generic;
using System.Text;

namespace RadarCiudadano.Core.Application.DTOs.Ai
{
     public record AiClassificationRequest(
        string? Subject,
        string Comment,
        IReadOnlyList<AiCategoryOption> Categories,
        IReadOnlyList<AiAreaOption> Areas,
        IReadOnlyList<AiIncidentOption> OpenIncidents);
}
