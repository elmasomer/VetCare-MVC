using VetCare.Web.Models.DTOs;

namespace VetCare.Web.Services.Interfaces;

public interface IReportService
{
    Task<List<VeterinarianDto>> GetAllVeterinariansAsync();
    Task<List<VeterinarianDto>> GetAvailableVeterinariansAsync(int clinicServiceId, DateOnly date);
    Task<List<ServiceRevenueReportDto>> GetServiceRevenueReportAsync();
}
