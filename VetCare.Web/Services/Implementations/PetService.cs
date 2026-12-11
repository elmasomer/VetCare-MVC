using Microsoft.EntityFrameworkCore;
using VetCare.Web.Data;
using VetCare.Web.Models.DTOs;
using VetCare.Web.Models.Entities;
using VetCare.Web.Services.Interfaces;

namespace VetCare.Web.Services.Implementations;

public class PetService : IPetService
{
    private readonly ApplicationDbContext _context;

    public PetService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<List<Pet>> GetPetsByOwnerAsync(string ownerUserId)
    {
        return await _context.Pets
            .Where(p => p.OwnerId == ownerUserId)
            .Include(p => p.Vaccinations)
            .OrderBy(p => p.Name)
            .ToListAsync();
    }

    public async Task<Pet?> GetPetForOwnerAsync(int petId, string ownerUserId)
    {
        return await _context.Pets
            .Include(p => p.Vaccinations)
            .Include(p => p.Appointments)
                .ThenInclude(a => a.ClinicService)
            .FirstOrDefaultAsync(p => p.Id == petId && p.OwnerId == ownerUserId);
    }

    public async Task<VaccinationScheduleDto?> GetVaccinationScheduleByPetNameAsync(string petName, string ownerUserId)
    {
        var normalized = petName.Trim().ToLower();

        var pet = await _context.Pets
            .Include(p => p.Vaccinations)
            .FirstOrDefaultAsync(p => p.OwnerId == ownerUserId && p.Name.ToLower() == normalized);

        if (pet is null)
            return null;

        var today = DateTime.Today;

        return new VaccinationScheduleDto
        {
            PetId = pet.Id,
            PetName = pet.Name,
            Species = pet.Species,
            PastVaccinations = pet.Vaccinations
                .OrderByDescending(v => v.AdministeredDate)
                .Select(v => new VaccinationItemDto
                {
                    Id = v.Id,
                    VaccineName = v.VaccineName,
                    AdministeredDate = v.AdministeredDate,
                    NextDueDate = v.NextDueDate
                })
                .ToList(),
            UpcomingVaccinations = pet.Vaccinations
                .Where(v => v.NextDueDate.HasValue && v.NextDueDate.Value.Date >= today)
                .OrderBy(v => v.NextDueDate)
                .Select(v => new VaccinationItemDto
                {
                    Id = v.Id,
                    VaccineName = v.VaccineName,
                    AdministeredDate = v.AdministeredDate,
                    NextDueDate = v.NextDueDate
                })
                .ToList()
        };
    }
}
