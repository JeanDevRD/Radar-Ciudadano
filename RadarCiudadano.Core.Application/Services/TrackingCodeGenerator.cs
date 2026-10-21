using RadarCiudadano.Core.Application.Helpers;
using RadarCiudadano.Core.Application.Interfaces;
using RadarCiudadano.Core.Domain.Interfaces;
using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;

namespace RadarCiudadano.Core.Application.Services
{
    public class TrackingCodeGenerator : ITrackingCodeGenerator
    {
        private const int MaxAttempts = 10;
        private readonly IReportRepository _reports;

        public TrackingCodeGenerator(IReportRepository reports)
        {
            _reports = reports;
        }

        public async Task<string> GenerateAsync()
        {
            var year = DominicanTime.ToLocal(DateTime.UtcNow).Year;

            for (var attempt = 0; attempt < MaxAttempts; attempt++)
            {
                var code = $"RC-{year}-{RandomNumberGenerator.GetInt32(0, 1_000_000):D6}";

                if (!await _reports.TrackingCodeExistsAsync(code))
                {
                    return code;
                }
            }

            throw new InvalidOperationException("No se pudo generar un código de seguimiento único.");
        }
    }
}

