using VetCare.Web.Models.DTOs;
using VetCare.Web.Models.Enums;

namespace VetCare.Web.Services.Interfaces;

public interface IAppointmentService
{
    Task<List<AvailableSlotDto>> GetAvailableSlotsAsync(int clinicServiceId, DateOnly date);
    Task<AppointmentResultDto> CreateAppointmentAsync(CreateAppointmentRequestDto request, string ownerUserId);
    Task<AppointmentResultDto> UpdateStatusAsync(int appointmentId, AppointmentStatus newStatus, string actorUserId, bool isAdmin);
    Task<AppointmentResultDto> AddExaminationNoteAsync(int appointmentId, string note, string veterinarianUserId);
}
