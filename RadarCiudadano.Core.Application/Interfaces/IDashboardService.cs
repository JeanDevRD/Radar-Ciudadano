using RadarCiudadano.Core.Application.DTOs.Dashboard;

namespace RadarCiudadano.Core.Application.Interfaces
{
    public interface IDashboardService
    {
        // filter.InstitutionId es obligatorio; el controlador lo toma de la sesión (RN-07), nunca del formulario.
        Task<InstitutionalDashboardDto> GetInstitutionalAsync(DashboardFilterDto filter);

        // Solo para el MAP. Sin datos personales (RN-08).
        Task<NationalDashboardDto> GetNationalAsync(DashboardFilterDto filter);
    }
}
