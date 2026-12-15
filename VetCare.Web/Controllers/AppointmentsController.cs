using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetCare.Web.Constants;
using VetCare.Web.Data;
using VetCare.Web.Models.DTOs;
using VetCare.Web.Models.Enums;
using VetCare.Web.Services.Interfaces;

namespace VetCare.Web.Controllers;

[Authorize(Roles = AppRoles.Member)]
public class AppointmentsController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly IAppointmentService _appointmentService;
    private readonly IPetService _petService;

    public AppointmentsController(ApplicationDbContext context, IAppointmentService appointmentService, IPetService petService)
    {
        _context = context;
        _appointmentService = appointmentService;
        _petService = petService;
    }

    public async Task<IActionResult> Index(int? serviceId, DateOnly? date)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var selectedDate = date ?? DateOnly.FromDateTime(DateTime.Today.AddDays(1));
        var services = await _context.ClinicServices.OrderBy(s => s.Name).ToListAsync();
        var selectedServiceId = serviceId ?? services.FirstOrDefault()?.Id ?? 0;

        ViewBag.Pets = await _petService.GetPetsByOwnerAsync(userId);
        ViewBag.Services = services;
        ViewBag.SelectedServiceId = selectedServiceId;
        ViewBag.SelectedDate = selectedDate;
        ViewBag.Slots = selectedServiceId > 0
            ? await _appointmentService.GetAvailableSlotsAsync(selectedServiceId, selectedDate)
            : new List<AvailableSlotDto>();

        var myAppointments = await _context.Appointments
            .Include(a => a.Pet)
            .Include(a => a.Veterinarian)
            .Include(a => a.ClinicService)
            .Where(a => a.Pet != null && a.Pet.OwnerId == userId)
            .OrderByDescending(a => a.AppointmentDateTime)
            .ToListAsync();

        return View(myAppointments);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Book(int petId, int veterinarianId, int clinicServiceId, DateTime appointmentDateTime)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var res = await _appointmentService.CreateAppointmentAsync(new CreateAppointmentRequestDto
        {
            PetId = petId,
            VeterinarianId = veterinarianId,
            ClinicServiceId = clinicServiceId,
            AppointmentDateTime = appointmentDateTime
        }, userId);

        TempData[res.Success ? "Success" : "Error"] = res.Message;
        return RedirectToAction(nameof(Index), new { serviceId = clinicServiceId, date = DateOnly.FromDateTime(appointmentDateTime) });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var app = await _context.Appointments.Include(a => a.Pet).FirstOrDefaultAsync(a => a.Id == id && a.Pet != null && a.Pet.OwnerId == userId);
        if (app is not null && app.Status == AppointmentStatus.Pending)
        {
            app.Status = AppointmentStatus.Cancelled;
            await _context.SaveChangesAsync();
            TempData["Success"] = "Randevu iptal edildi.";
        }
        return RedirectToAction(nameof(Index));
    }
}
