using AutoMapper;
using RadarCiudadano.Core.Application.DTOs.Report;
using RadarCiudadano.Core.Application.Interfaces;
using RadarCiudadano.Core.Domain.Entities;
using RadarCiudadano.Core.Domain.Interfaces;
using System;
using System.Collections.Generic;
using System.Text;

namespace RadarCiudadano.Core.Application.Services
{
    public class ReportService : BaseServices<Report, ReportDto>, IReportService
    {
        public ReportService(IReportRepository repository, IMapper map) : base(map, repository)
        {

        }

        public async Task<List<ReportDto>> GetAllQueryWithInclude()
        {
            try
            {
                var entities = await GetAllQueryWithInclude(new List<string> { "Area", "Category","Institution","Incident","ReportHistories" });
                if (entities == null)
                {
                    return new List<ReportDto>();
                }
                return entities;
            }
            catch (Exception ex)
            {
                throw new Exception($"Error in GetAllQueryWithInclude: {ex.Message}");
            }
        }
    }
}
