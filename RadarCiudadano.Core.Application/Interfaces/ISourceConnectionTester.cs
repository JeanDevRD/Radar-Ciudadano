using RadarCiudadano.Core.Application.DTOs.SourceConfiguration;
using System;
using System.Collections.Generic;
using System.Text;

namespace RadarCiudadano.Core.Application.Interfaces
{
    public interface ISourceConnectionTester
    {
        string Type { get; }
        Task<SourceTestResultDto> TestAsync(string parametersJson, CancellationToken cancellationToken = default);

    }
}
