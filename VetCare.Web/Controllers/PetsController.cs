using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetCare.Web.Constants;
using VetCare.Web.Data;
using VetCare.Web.Models.Entities;
using VetCare.Web.Services.Interfaces;

namespace VetCare.Web.Controllers;

[Authorize(Roles = AppRoles.Member)]
public class PetsController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly IPetService _petService;

    public PetsController(ApplicationDbContext context, IPetService petService)
    {
        _context = context;
        _petService = petService;
    }

    public async Task<IActionResult> Index()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var pets = await _petService.GetPetsByOwnerAsync(userId);
        return View(pets);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(string name, string species, string breed, DateTime birthDate, double weightKg)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        if (!string.IsNullOrWhiteSpace(name) && !string.IsNullOrWhiteSpace(species))
        {
            _context.Pets.Add(new Pet
            {
                Name = name.Trim(),
                Species = species.Trim(),
                Breed = string.IsNullOrWhiteSpace(breed) ? "Belirtilmedi" : breed.Trim(),
                BirthDate = DateTime.SpecifyKind(birthDate == default ? DateTime.UtcNow.AddYears(-1) : birthDate, DateTimeKind.Utc),
                WeightKg = weightKg > 0 ? weightKg : 1.0,
                OwnerId = userId
            });
            await _context.SaveChangesAsync();
            TempData["Success"] = "Evcil hayvan eklendi.";
        }
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Details(int id)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var pet = await _petService.GetPetForOwnerAsync(id, userId);
        if (pet is null) return NotFound();
        return View(pet);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddVaccination(int petId, string vaccineName, DateTime administeredDate, DateTime? nextDueDate, string? notes)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var pet = await _petService.GetPetForOwnerAsync(petId, userId);
        if (pet is null) return NotFound();

        _context.VaccinationRecords.Add(new VaccinationRecord
        {
            PetId = pet.Id,
            VaccineName = vaccineName.Trim(),
            AdministeredDate = DateTime.SpecifyKind(administeredDate, DateTimeKind.Utc),
            NextDueDate = nextDueDate.HasValue ? DateTime.SpecifyKind(nextDueDate.Value, DateTimeKind.Utc) : null,
            Notes = notes?.Trim()
        });
        await _context.SaveChangesAsync();
        TempData["Success"] = "Aşı kaydı eklendi.";
        return RedirectToAction(nameof(Details), new { id = petId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var pet = await _petService.GetPetForOwnerAsync(id, userId);
        if (pet is null) return NotFound();

        if (!pet.Appointments.Any())
        {
            _context.Pets.Remove(pet);
            await _context.SaveChangesAsync();
            TempData["Success"] = "Kayıt silindi.";
        }
        else
        {
            TempData["Error"] = "Randevu geçmişi bulunan hayvan kaydı silinemez.";
        }
        return RedirectToAction(nameof(Index));
    }
}
