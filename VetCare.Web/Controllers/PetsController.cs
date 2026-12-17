using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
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
        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > 80 ||
            string.IsNullOrWhiteSpace(species) || species.Trim().Length > 50)
        {
            TempData["Error"] = "Evcil hayvan adı ve türü zorunludur.";
            return RedirectToAction(nameof(Index));
        }

        if (birthDate == default || birthDate.Date > DateTime.Today)
        {
            TempData["Error"] = "Geçerli bir doğum tarihi girin (bugünden ileri olamaz).";
            return RedirectToAction(nameof(Index));
        }

        if (weightKg < 0.1 || weightKg > 200)
        {
            TempData["Error"] = "Kilo 0.1 ile 200 kg arasında olmalıdır.";
            return RedirectToAction(nameof(Index));
        }

        _context.Pets.Add(new Pet
        {
            Name = name.Trim(),
            Species = species.Trim(),
            Breed = string.IsNullOrWhiteSpace(breed) ? "Belirtilmedi" : breed.Trim(),
            BirthDate = DateTime.SpecifyKind(birthDate, DateTimeKind.Utc),
            WeightKg = weightKg,
            OwnerId = userId
        });
        await _context.SaveChangesAsync();
        TempData["Success"] = "Evcil hayvan eklendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Update(int id, string name, string species, string breed, DateTime birthDate, double weightKg)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var pet = await _petService.GetPetForOwnerAsync(id, userId);
        if (pet is null) return NotFound();

        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > 80 ||
            string.IsNullOrWhiteSpace(species) || species.Trim().Length > 50)
        {
            TempData["Error"] = "Ad ve tür alanları boş bırakılamaz.";
            return RedirectToAction(nameof(Index));
        }

        if (birthDate == default || birthDate.Date > DateTime.Today)
        {
            TempData["Error"] = "Geçerli bir doğum tarihi girin (bugünden ileri olamaz).";
            return RedirectToAction(nameof(Index));
        }

        if (weightKg < 0.1 || weightKg > 200)
        {
            TempData["Error"] = "Kilo 0.1 ile 200 kg arasında olmalıdır.";
            return RedirectToAction(nameof(Index));
        }

        pet.Name = name.Trim();
        pet.Species = species.Trim();
        pet.Breed = string.IsNullOrWhiteSpace(breed) ? "Belirtilmedi" : breed.Trim();
        pet.BirthDate = DateTime.SpecifyKind(birthDate, DateTimeKind.Utc);
        pet.WeightKg = weightKg;

        await _context.SaveChangesAsync();
        TempData["Success"] = "Evcil hayvan bilgileri güncellendi.";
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

        if (string.IsNullOrWhiteSpace(vaccineName) || vaccineName.Trim().Length > 120)
        {
            TempData["Error"] = "Aşı adı zorunludur ve en fazla 120 karakter olabilir.";
            return RedirectToAction(nameof(Details), new { id = petId });
        }

        if (administeredDate == default)
        {
            TempData["Error"] = "Aşı yapılma tarihi zorunludur.";
            return RedirectToAction(nameof(Details), new { id = petId });
        }

        if (nextDueDate.HasValue && nextDueDate.Value.Date < administeredDate.Date)
        {
            TempData["Error"] = "Sonraki doz tarihi, aşı yapılma tarihinden önce olamaz.";
            return RedirectToAction(nameof(Details), new { id = petId });
        }

        _context.VaccinationRecords.Add(new VaccinationRecord
        {
            PetId = pet.Id,
            VaccineName = vaccineName.Trim(),
            AdministeredDate = DateTime.SpecifyKind(administeredDate, DateTimeKind.Utc),
            NextDueDate = nextDueDate.HasValue ? DateTime.SpecifyKind(nextDueDate.Value, DateTimeKind.Utc) : null,
            Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim()
        });
        await _context.SaveChangesAsync();
        TempData["Success"] = "Aşı kaydı eklendi.";
        return RedirectToAction(nameof(Details), new { id = petId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateVaccination(int id, int petId, string vaccineName, DateTime administeredDate, DateTime? nextDueDate, string? notes)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var vac = await _context.VaccinationRecords
            .Include(v => v.Pet)
            .FirstOrDefaultAsync(v => v.Id == id && v.Pet != null && v.Pet.OwnerId == userId);

        if (vac is null) return NotFound();

        if (string.IsNullOrWhiteSpace(vaccineName) || vaccineName.Trim().Length > 120)
        {
            TempData["Error"] = "Aşı adı boş bırakılamaz.";
            return RedirectToAction(nameof(Details), new { id = vac.PetId });
        }

        if (administeredDate == default)
        {
            TempData["Error"] = "Aşı yapılma tarihi zorunludur.";
            return RedirectToAction(nameof(Details), new { id = vac.PetId });
        }

        if (nextDueDate.HasValue && nextDueDate.Value.Date < administeredDate.Date)
        {
            TempData["Error"] = "Sonraki doz tarihi, aşı yapılma tarihinden önce olamaz.";
            return RedirectToAction(nameof(Details), new { id = vac.PetId });
        }

        vac.VaccineName = vaccineName.Trim();
        vac.AdministeredDate = DateTime.SpecifyKind(administeredDate, DateTimeKind.Utc);
        vac.NextDueDate = nextDueDate.HasValue ? DateTime.SpecifyKind(nextDueDate.Value, DateTimeKind.Utc) : null;
        vac.Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
        await _context.SaveChangesAsync();
        TempData["Success"] = "Aşı kaydı güncellendi.";
        return RedirectToAction(nameof(Details), new { id = vac.PetId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteVaccination(int id, int petId)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var vac = await _context.VaccinationRecords
            .Include(v => v.Pet)
            .FirstOrDefaultAsync(v => v.Id == id && v.Pet != null && v.Pet.OwnerId == userId);

        if (vac is null) return NotFound();

        int actualPetId = vac.PetId;
        _context.VaccinationRecords.Remove(vac);
        await _context.SaveChangesAsync();
        TempData["Success"] = "Aşı kaydı silindi.";
        return RedirectToAction(nameof(Details), new { id = actualPetId });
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
