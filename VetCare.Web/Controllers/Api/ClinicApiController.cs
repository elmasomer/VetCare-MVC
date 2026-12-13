using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetCare.Web.Constants;
using VetCare.Web.Models.DTOs;
using VetCare.Web.Services.Interfaces;

namespace VetCare.Web.Controllers.Api;

[ApiController]
[Route("api/clinic")]
public class ClinicApiController : ControllerBase
{
    private readonly IReportService _reportService;
    private readonly IPetService _petService;
    private readonly IAppointmentService _appointmentService;

    public ClinicApiController(
        IReportService reportService,
        IPetService petService,
        IAppointmentService appointmentService)
    {
        _reportService = reportService;
        _petService = petService;
        _appointmentService = appointmentService;
    }

    [HttpGet("veterinarians")]
    public async Task<ActionResult<List<VeterinarianDto>>> GetVeterinarians()
    {
        var vets = await _reportService.GetAllVeterinariansAsync();
        return Ok(vets);
    }

    [HttpGet("available-veterinarians")]
    public async Task<ActionResult<List<VeterinarianDto>>> GetAvailableVeterinarians(
        [FromQuery] int serviceId,
        [FromQuery] DateOnly date)
    {
        if (serviceId <= 0)
            return BadRequest(new { message = "Geçerli bir hizmet ID giriniz." });

        var vets = await _reportService.GetAvailableVeterinariansAsync(serviceId, date);
        return Ok(vets);
    }

    [HttpGet("available-slots")]
    public async Task<ActionResult<List<AvailableSlotDto>>> GetAvailableSlots(
        [FromQuery] int serviceId,
        [FromQuery] DateOnly date)
    {
        if (serviceId <= 0)
            return BadRequest(new { message = "Geçerli bir hizmet ID giriniz." });

        var slots = await _appointmentService.GetAvailableSlotsAsync(serviceId, date);
        return Ok(slots);
    }

    [Authorize(Roles = AppRoles.Admin)]
    [HttpGet("revenue-report")]
    public async Task<ActionResult<List<ServiceRevenueReportDto>>> GetRevenueReport()
    {
        var report = await _reportService.GetServiceRevenueReportAsync();
        return Ok(report);
    }

    [Authorize]
    [HttpGet("pets/{petName}/vaccinations")]
    public async Task<ActionResult<VaccinationScheduleDto>> GetVaccinationSchedule(string petName)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
            return Unauthorized();

        var schedule = await _petService.GetVaccinationScheduleByPetNameAsync(petName, userId);
        if (schedule is null)
            return NotFound(new { message = "Evcil hayvan bulunamadı." });

        return Ok(schedule);
    }

    [Authorize]
    [HttpPost("appointments")]
    public async Task<ActionResult<AppointmentResultDto>> CreateAppointment([FromBody] CreateAppointmentRequestDto request)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
            return Unauthorized();

        var result = await _appointmentService.CreateAppointmentAsync(request, userId);
        if (!result.Success)
            return BadRequest(result);

        return StatusCode(StatusCodes.Status201Created, result);
    }
}
