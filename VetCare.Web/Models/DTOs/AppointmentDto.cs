using System.ComponentModel.DataAnnotations;
using VetCare.Web.Models.Enums;

namespace VetCare.Web.Models.DTOs;

public class CreateAppointmentRequestDto
{
    [Required]
    public int PetId { get; set; }

    [Required]
    public int VeterinarianId { get; set; }

    [Required]
    public int ClinicServiceId { get; set; }

    [Required]
    public DateTime AppointmentDateTime { get; set; }
}

public class AppointmentResultDto
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public int? AppointmentId { get; set; }
    public AppointmentStatus? Status { get; set; }
}

public class ServiceRevenueReportDto
{
    public int ClinicServiceId { get; set; }
    public string ServiceName { get; set; } = string.Empty;
    public int AppointmentCount { get; set; }
    public decimal TotalRevenue { get; set; }
}
