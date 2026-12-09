using VetCare.Web.Models.DTOs;
using VetCare.Web.Models.Entities;

namespace VetCare.Web.Services.Interfaces;

public interface IPetService
{
    Task<List<Pet>> GetPetsByOwnerAsync(string ownerUserId);
    Task<Pet?> GetPetForOwnerAsync(int petId, string ownerUserId);
    Task<VaccinationScheduleDto?> GetVaccinationScheduleByPetNameAsync(string petName, string ownerUserId);
}
