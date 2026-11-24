using RadarCiudadano.Core.Application.DTOs.Report;
using RadarCiudadano.Core.Domain.Common;
using System;
using System.Collections.Generic;
using System.Text;

namespace RadarCiudadano.Core.Application.ViewModels.Report
{
    public class ReportIndexViewModel
    {
        public required PageResult<ReportListItemDto> Reports { get; set; }
        public required ReportFilterViewModel Filter { get; set; }
    }
}
