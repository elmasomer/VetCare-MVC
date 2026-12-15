using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetCare.Web.Constants;
using VetCare.Web.Data;
using VetCare.Web.Models.Enums;
using VetCare.Web.Services.Interfaces;

namespace VetCare.Web.Controllers;

[Authorize(Roles = AppRoles.Veterinarian)]
public class VetPanelController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly IAppointmentService _appointmentService;

    public VetPanelController(ApplicationDbContext context, IAppointmentService appointmentService)
    {
        _context = context;
        _appointmentService = appointmentService;
    }

    public async Task<IActionResult> Index()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var appointments = await _context.Appointments
            .Include(a => a.Pet)
            .Include(a => a.ClinicService)
            .Include(a => a.Veterinarian)
            .Where(a => a.Veterinarian != null && a.Veterinarian.UserId == userId)
            .OrderByDescending(a => a.AppointmentDateTime)
            .ToListAsync();

        return View(appointments);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangeStatus(int id, AppointmentStatus status)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var res = await _appointmentService.UpdateStatusAsync(id, status, userId, isAdmin: false);
        TempData[res.Success ? "Success" : "Error"] = res.Message;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveNote(int id, string note)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var res = await _appointmentService.AddExaminationNoteAsync(id, note, userId);
        TempData[res.Success ? "Success" : "Error"] = res.Message;
        return RedirectToAction(nameof(Index));
    }
}
