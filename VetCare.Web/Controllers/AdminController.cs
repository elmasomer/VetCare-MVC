using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetCare.Web.Constants;
using VetCare.Web.Data;
using VetCare.Web.Models.Entities;
using VetCare.Web.Services.Interfaces;

namespace VetCare.Web.Controllers;

[Authorize(Roles = AppRoles.Admin)]
public class AdminController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IReportService _reportService;

    public AdminController(ApplicationDbContext context, UserManager<ApplicationUser> userManager, IReportService reportService)
    {
        _context = context;
        _userManager = userManager;
        _reportService = reportService;
    }

    public async Task<IActionResult> Index()
    {
        ViewBag.Clinic = await _context.Clinics.FirstOrDefaultAsync();
        ViewBag.Services = await _context.ClinicServices.OrderBy(s => s.Name).ToListAsync();
        ViewBag.Veterinarians = await _context.Veterinarians
            .Include(v => v.VeterinarianServices).ThenInclude(vs => vs.ClinicService)
            .Include(v => v.Availabilities)
            .ToListAsync();
        ViewBag.RevenueReport = await _reportService.GetServiceRevenueReportAsync();
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddService(string name, string? description, int durationMinutes, decimal price)
    {
        var clinic = await _context.Clinics.FirstOrDefaultAsync();
        if (clinic is not null && !string.IsNullOrWhiteSpace(name))
        {
            _context.ClinicServices.Add(new ClinicService
            {
                Name = name.Trim(),
                Description = description?.Trim(),
                DurationMinutes = durationMinutes > 0 ? durationMinutes : 30,
                Price = price >= 0 ? price : 0,
                ClinicId = clinic.Id
            });
            await _context.SaveChangesAsync();
            TempData["Success"] = "Hizmet eklendi.";
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteService(int id)
    {
        var service = await _context.ClinicServices.FindAsync(id);
        if (service is not null && !await _context.Appointments.AnyAsync(a => a.ClinicServiceId == id))
        {
            _context.ClinicServices.Remove(service);
            await _context.SaveChangesAsync();
            TempData["Success"] = "Hizmet silindi.";
        }
        else
        {
            TempData["Error"] = "Aktif randevusu bulunan hizmet silinemez.";
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddVeterinarian(string fullName, string email, string specialization, string? phone, int[] serviceIds)
    {
        var clinic = await _context.Clinics.FirstOrDefaultAsync();
        if (clinic is null || string.IsNullOrWhiteSpace(fullName) || string.IsNullOrWhiteSpace(email))
        {
            TempData["Error"] = "Ad soyad ve e-posta zorunludur.";
            return RedirectToAction(nameof(Index));
        }

        var user = new ApplicationUser { UserName = email.Trim(), Email = email.Trim(), FullName = fullName.Trim(), EmailConfirmed = true };
        var createRes = await _userManager.CreateAsync(user, "sau");
        if (!createRes.Succeeded)
        {
            TempData["Error"] = string.Join(", ", createRes.Errors.Select(e => e.Description));
            return RedirectToAction(nameof(Index));
        }

        await _userManager.AddToRoleAsync(user, AppRoles.Veterinarian);

        var vet = new Veterinarian
        {
            FullName = fullName.Trim(),
            Specialization = specialization.Trim(),
            Phone = phone?.Trim(),
            UserId = user.Id,
            ClinicId = clinic.Id
        };
        _context.Veterinarians.Add(vet);
        await _context.SaveChangesAsync();

        foreach (var sid in serviceIds.Distinct())
            _context.VeterinarianServices.Add(new VeterinarianService { VeterinarianId = vet.Id, ClinicServiceId = sid });

        foreach (var day in new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday })
            _context.VeterinarianAvailabilities.Add(new VeterinarianAvailability { VeterinarianId = vet.Id, DayOfWeek = day, StartTime = new TimeSpan(9, 0, 0), EndTime = new TimeSpan(18, 0, 0) });

        await _context.SaveChangesAsync();
        TempData["Success"] = "Veteriner hekim ve çalışma saatleri tanımlandı (Şifre: sau).";
        return RedirectToAction(nameof(Index));
    }
}
