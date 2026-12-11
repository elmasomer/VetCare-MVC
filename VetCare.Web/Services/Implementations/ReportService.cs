using Microsoft.EntityFrameworkCore;
using VetCare.Web.Data;
using VetCare.Web.Models.DTOs;
using VetCare.Web.Models.Enums;
using VetCare.Web.Services.Interfaces;

namespace VetCare.Web.Services.Implementations;

public class ReportService : IReportService
{
    private readonly ApplicationDbContext _context;

    public ReportService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<List<VeterinarianDto>> GetAllVeterinariansAsync()
    {
        return await _context.Veterinarians
            .Include(v => v.Clinic)
            .Include(v => v.VeterinarianServices)
                .ThenInclude(vs => vs.ClinicService)
            .Select(v => new VeterinarianDto
            {
                Id = v.Id,
                FullName = v.FullName,
                Specialization = v.Specialization,
                ClinicName = v.Clinic != null ? v.Clinic.Name : string.Empty,
                Services = v.VeterinarianServices
                    .Where(vs => vs.ClinicService != null)
                    .Select(vs => vs.ClinicService!.Name)
                    .ToList()
            })
            .ToListAsync();
    }

    public async Task<List<VeterinarianDto>> GetAvailableVeterinariansAsync(int clinicServiceId, DateOnly date)
    {
        return await _context.Veterinarians
            .Where(v => v.VeterinarianServices.Any(vs => vs.ClinicServiceId == clinicServiceId) &&
                        v.Availabilities.Any(a => a.DayOfWeek == date.DayOfWeek))
            .Include(v => v.Clinic)
            .Include(v => v.VeterinarianServices)
                .ThenInclude(vs => vs.ClinicService)
            .Select(v => new VeterinarianDto
            {
                Id = v.Id,
                FullName = v.FullName,
                Specialization = v.Specialization,
                ClinicName = v.Clinic != null ? v.Clinic.Name : string.Empty,
                Services = v.VeterinarianServices
                    .Where(vs => vs.ClinicService != null)
                    .Select(vs => vs.ClinicService!.Name)
                    .ToList()
            })
            .ToListAsync();
    }

    public async Task<List<ServiceRevenueReportDto>> GetServiceRevenueReportAsync()
    {
        return await _context.ClinicServices
            .Select(s => new ServiceRevenueReportDto
            {
                ClinicServiceId = s.Id,
                ServiceName = s.Name,
                AppointmentCount = s.Appointments.Count(a =>
                    a.Status == AppointmentStatus.Approved || a.Status == AppointmentStatus.Completed),
                TotalRevenue = s.Appointments
                    .Where(a => a.Status == AppointmentStatus.Approved || a.Status == AppointmentStatus.Completed)
                    .Sum(a => (decimal?)a.Price) ?? 0m
            })
            .OrderByDescending(r => r.TotalRevenue)
            .ToListAsync();
    }
}
