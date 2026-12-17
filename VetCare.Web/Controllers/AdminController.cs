using System.ComponentModel.DataAnnotations;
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

    public AdminController(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager,
        IReportService reportService)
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
            .OrderBy(v => v.FullName)
            .ToListAsync();
        ViewBag.Appointments = await _context.Appointments
            .Include(a => a.Pet)
            .Include(a => a.Veterinarian)
            .Include(a => a.ClinicService)
            .OrderByDescending(a => a.CreatedAt)
            .ThenByDescending(a => a.Id)
            .ToListAsync();
        ViewBag.RevenueReport = await _reportService.GetServiceRevenueReportAsync();
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateClinic(int id, string name, string address, string phone, string openingTime, string closingTime)
    {
        var clinic = await _context.Clinics.FindAsync(id);
        if (clinic is null)
        {
            TempData["Error"] = "Klinik bulunamadı.";
            return RedirectToAction(nameof(Index));
        }

        if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(address) || string.IsNullOrWhiteSpace(phone))
        {
            TempData["Error"] = "Klinik adı, adres ve telefon alanları zorunludur.";
            return RedirectToAction(nameof(Index));
        }

        if (name.Trim().Length > 150 || address.Trim().Length > 300 || phone.Trim().Length > 20)
        {
            TempData["Error"] = "Klinik alanları izin verilen uzunluğu aşıyor.";
            return RedirectToAction(nameof(Index));
        }

        if (!TimeSpan.TryParse(openingTime, out var open) || !TimeSpan.TryParse(closingTime, out var close) || close <= open)
        {
            TempData["Error"] = "Geçerli bir saat aralığı girin (kapanış saati açılış saatinden sonra olmalıdır).";
            return RedirectToAction(nameof(Index));
        }

        clinic.Name = name.Trim();
        clinic.Address = address.Trim();
        clinic.Phone = phone.Trim();
        clinic.OpeningTime = open;
        clinic.ClosingTime = close;
        await _context.SaveChangesAsync();
        TempData["Success"] = "Klinik bilgileri güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddService(string name, string? description, int durationMinutes, decimal price)
    {
        var clinic = await _context.Clinics.FirstOrDefaultAsync();
        if (clinic is null)
        {
            TempData["Error"] = "Klinik kaydı bulunamadı.";
            return RedirectToAction(nameof(Index));
        }

        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > 100)
        {
            TempData["Error"] = "Hizmet adı zorunludur ve en fazla 100 karakter olabilir.";
            return RedirectToAction(nameof(Index));
        }

        if (!string.IsNullOrWhiteSpace(description) && description.Trim().Length > 500)
        {
            TempData["Error"] = "Hizmet açıklaması en fazla 500 karakter olabilir.";
            return RedirectToAction(nameof(Index));
        }

        if (durationMinutes < 5 || durationMinutes > 480)
        {
            TempData["Error"] = "Hizmet süresi 5 ile 480 dakika arasında olmalıdır.";
            return RedirectToAction(nameof(Index));
        }

        if (price < 0 || price > 100000)
        {
            TempData["Error"] = "Ücret 0 ile 100.000 TL arasında olmalıdır.";
            return RedirectToAction(nameof(Index));
        }

        _context.ClinicServices.Add(new ClinicService
        {
            Name = name.Trim(),
            Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim(),
            DurationMinutes = durationMinutes,
            Price = price,
            ClinicId = clinic.Id
        });
        await _context.SaveChangesAsync();
        TempData["Success"] = "Hizmet eklendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateService(int id, string name, string? description, int durationMinutes, decimal price)
    {
        var service = await _context.ClinicServices.FindAsync(id);
        if (service is null)
        {
            TempData["Error"] = "Hizmet bulunamadı.";
            return RedirectToAction(nameof(Index));
        }

        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > 100)
        {
            TempData["Error"] = "Hizmet adı zorunludur ve en fazla 100 karakter olabilir.";
            return RedirectToAction(nameof(Index));
        }

        if (!string.IsNullOrWhiteSpace(description) && description.Trim().Length > 500)
        {
            TempData["Error"] = "Hizmet açıklaması en fazla 500 karakter olabilir.";
            return RedirectToAction(nameof(Index));
        }

        if (durationMinutes < 5 || durationMinutes > 480)
        {
            TempData["Error"] = "Hizmet süresi 5 ile 480 dakika arasında olmalıdır.";
            return RedirectToAction(nameof(Index));
        }

        if (price < 0 || price > 100000)
        {
            TempData["Error"] = "Ücret 0 ile 100.000 TL arasında olmalıdır.";
            return RedirectToAction(nameof(Index));
        }

        service.Name = name.Trim();
        service.Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        service.DurationMinutes = durationMinutes;
        service.Price = price;
        await _context.SaveChangesAsync();
        TempData["Success"] = "Hizmet güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteService(int id)
    {
        var service = await _context.ClinicServices
            .Include(s => s.VeterinarianServices)
            .FirstOrDefaultAsync(s => s.Id == id);

        if (service is null)
        {
            TempData["Error"] = "Hizmet bulunamadı.";
            return RedirectToAction(nameof(Index));
        }

        if (await _context.Appointments.AnyAsync(a => a.ClinicServiceId == id))
        {
            TempData["Error"] = "Randevu kaydı bulunan hizmet silinemez.";
            return RedirectToAction(nameof(Index));
        }

        _context.VeterinarianServices.RemoveRange(service.VeterinarianServices);
        _context.ClinicServices.Remove(service);
        await _context.SaveChangesAsync();
        TempData["Success"] = "Hizmet silindi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddVeterinarian(string fullName, string email, string specialization, string? phone, int[] serviceIds)
    {
        var clinic = await _context.Clinics.FirstOrDefaultAsync();
        if (clinic is null)
        {
            TempData["Error"] = "Klinik kaydı bulunamadı.";
            return RedirectToAction(nameof(Index));
        }

        if (string.IsNullOrWhiteSpace(fullName) || fullName.Trim().Length > 120)
        {
            TempData["Error"] = "Ad soyad zorunludur ve en fazla 120 karakter olabilir.";
            return RedirectToAction(nameof(Index));
        }

        if (string.IsNullOrWhiteSpace(email) || !new EmailAddressAttribute().IsValid(email.Trim()))
        {
            TempData["Error"] = "Geçerli bir e-posta adresi girin.";
            return RedirectToAction(nameof(Index));
        }

        if (string.IsNullOrWhiteSpace(specialization) || specialization.Trim().Length > 200)
        {
            TempData["Error"] = "Uzmanlık alanı zorunludur ve en fazla 200 karakter olabilir.";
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
            Phone = string.IsNullOrWhiteSpace(phone) ? null : phone.Trim(),
            UserId = user.Id,
            ClinicId = clinic.Id
        };
        _context.Veterinarians.Add(vet);
        await _context.SaveChangesAsync();

        foreach (var sid in (serviceIds ?? Array.Empty<int>()).Distinct())
            _context.VeterinarianServices.Add(new VeterinarianService { VeterinarianId = vet.Id, ClinicServiceId = sid });
        foreach (var day in new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday })
            _context.VeterinarianAvailabilities.Add(new VeterinarianAvailability { VeterinarianId = vet.Id, DayOfWeek = day, StartTime = new TimeSpan(9, 0, 0), EndTime = new TimeSpan(18, 0, 0) });

        await _context.SaveChangesAsync();
        TempData["Success"] = "Veteriner hekim ve varsayılan çalışma saatleri tanımlandı (Şifre: sau).";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateVeterinarian(int id, string fullName, string specialization, string? phone, int[] serviceIds)
    {
        var vet = await _context.Veterinarians.Include(v => v.VeterinarianServices).FirstOrDefaultAsync(v => v.Id == id);
        if (vet is null)
        {
            TempData["Error"] = "Veteriner hekim bulunamadı.";
            return RedirectToAction(nameof(Index));
        }

        if (string.IsNullOrWhiteSpace(fullName) || fullName.Trim().Length > 120 ||
            string.IsNullOrWhiteSpace(specialization) || specialization.Trim().Length > 200)
        {
            TempData["Error"] = "Ad soyad ve uzmanlık alanı zorunludur.";
            return RedirectToAction(nameof(Index));
        }

        vet.FullName = fullName.Trim();
        vet.Specialization = specialization.Trim();
        vet.Phone = string.IsNullOrWhiteSpace(phone) ? null : phone.Trim();
        if (!string.IsNullOrEmpty(vet.UserId))
        {
            var user = await _userManager.FindByIdAsync(vet.UserId);
            if (user is not null) { user.FullName = vet.FullName; await _userManager.UpdateAsync(user); }
        }

        _context.VeterinarianServices.RemoveRange(vet.VeterinarianServices);
        foreach (var sid in (serviceIds ?? Array.Empty<int>()).Distinct())
            _context.VeterinarianServices.Add(new VeterinarianService { VeterinarianId = vet.Id, ClinicServiceId = sid });

        await _context.SaveChangesAsync();
        TempData["Success"] = "Veteriner hekim bilgileri güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteVeterinarian(int id)
    {
        var vet = await _context.Veterinarians
            .Include(v => v.VeterinarianServices)
            .Include(v => v.Availabilities)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (vet is null) return RedirectToAction(nameof(Index));
        if (await _context.Appointments.AnyAsync(a => a.VeterinarianId == id))
        {
            TempData["Error"] = "Randevu kaydı bulunan veteriner hekim silinemez.";
            return RedirectToAction(nameof(Index));
        }

        var userId = vet.UserId;
        _context.VeterinarianServices.RemoveRange(vet.VeterinarianServices);
        _context.VeterinarianAvailabilities.RemoveRange(vet.Availabilities);
        _context.Veterinarians.Remove(vet);
        await _context.SaveChangesAsync();
        if (!string.IsNullOrEmpty(userId))
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user is not null) await _userManager.DeleteAsync(user);
        }

        TempData["Success"] = "Veteriner hekim silindi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddAvailability(int veterinarianId, DayOfWeek dayOfWeek, string startTime, string endTime)
    {
        var vet = await _context.Veterinarians.Include(v => v.Availabilities).FirstOrDefaultAsync(v => v.Id == veterinarianId);
        if (vet is null)
        {
            TempData["Error"] = "Veteriner hekim bulunamadı.";
            return RedirectToAction(nameof(Index));
        }

        if (!TimeSpan.TryParse(startTime, out var start) || !TimeSpan.TryParse(endTime, out var end) || end <= start)
        {
            TempData["Error"] = "Geçerli bir çalışma aralığı girin (bitiş saati başlangıç saatinden sonra olmalıdır).";
            return RedirectToAction(nameof(Index));
        }

        bool overlaps = vet.Availabilities.Any(a => a.DayOfWeek == dayOfWeek && start < a.EndTime && end > a.StartTime);
        if (overlaps)
        {
            TempData["Error"] = "Bu hekim için seçilen gün ve saat aralığı mevcut bir çalışma saatiyle çakışıyor.";
            return RedirectToAction(nameof(Index));
        }

        _context.VeterinarianAvailabilities.Add(new VeterinarianAvailability
        {
            VeterinarianId = veterinarianId,
            DayOfWeek = dayOfWeek,
            StartTime = start,
            EndTime = end
        });
        await _context.SaveChangesAsync();
        TempData["Success"] = "Çalışma saati eklendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateAvailability(int id, DayOfWeek dayOfWeek, string startTime, string endTime)
    {
        var avail = await _context.VeterinarianAvailabilities.FindAsync(id);
        if (avail is null)
        {
            TempData["Error"] = "Çalışma saati kaydı bulunamadı.";
            return RedirectToAction(nameof(Index));
        }

        if (!TimeSpan.TryParse(startTime, out var start) || !TimeSpan.TryParse(endTime, out var end) || end <= start)
        {
            TempData["Error"] = "Geçerli bir çalışma aralığı girin (bitiş saati başlangıç saatinden sonra olmalıdır).";
            return RedirectToAction(nameof(Index));
        }

        bool overlaps = await _context.VeterinarianAvailabilities.AnyAsync(a =>
            a.VeterinarianId == avail.VeterinarianId &&
            a.Id != id &&
            a.DayOfWeek == dayOfWeek &&
            start < a.EndTime &&
            end > a.StartTime);

        if (overlaps)
        {
            TempData["Error"] = "Güncellenen saat aralığı aynı gündeki başka bir kayıtla çakışıyor.";
            return RedirectToAction(nameof(Index));
        }

        avail.DayOfWeek = dayOfWeek;
        avail.StartTime = start;
        avail.EndTime = end;
        await _context.SaveChangesAsync();
        TempData["Success"] = "Çalışma saati güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteAvailability(int id)
    {
        var avail = await _context.VeterinarianAvailabilities.FindAsync(id);
        if (avail is not null)
        {
            _context.VeterinarianAvailabilities.Remove(avail);
            await _context.SaveChangesAsync();
            TempData["Success"] = "Çalışma saati silindi.";
        }
        return RedirectToAction(nameof(Index));
    }
}
