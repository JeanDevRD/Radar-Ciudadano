using RadarCiudadano.Core.Application.DTOs.SourceConfiguration;
using RadarCiudadano.Core.Domain.Common.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace RadarCiudadano.Core.Application.DTOs.Report
{
    public class ReportIntakeResultDto
    {
        public ReportIntakeOutcome Outcome { get; init; }
        public string? TrackingCode { get; init; }
        public bool AiClassified { get; init; }
        public List<FieldErrorDto> Errors { get; init; } = [];   // Key = campo del formulario ("Comment", "ContactEmail"...)

        public static ReportIntakeResultDto Created(string code, bool aiClassified) =>
            new() { Outcome = ReportIntakeOutcome.Created, TrackingCode = code, AiClassified = aiClassified };

        public static ReportIntakeResultDto Duplicate() => new() { Outcome = ReportIntakeOutcome.Duplicate };

        public static ReportIntakeResultDto Invalid(List<FieldErrorDto> errors) =>
            new() { Outcome = ReportIntakeOutcome.Invalid, Errors = errors };
    }
}
