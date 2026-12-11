using Microsoft.EntityFrameworkCore;
using VetCare.Web.Data;
using VetCare.Web.Models.DTOs;
using VetCare.Web.Models.Entities;
using VetCare.Web.Models.Enums;
using VetCare.Web.Services.Interfaces;

namespace VetCare.Web.Services.Implementations;

public class AppointmentService : IAppointmentService
{
    private readonly ApplicationDbContext _context;

    public AppointmentService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<List<AvailableSlotDto>> GetAvailableSlotsAsync(int clinicServiceId, DateOnly date)
    {
        var service = await _context.ClinicServices.FindAsync(clinicServiceId);
        if (service is null)
            return new List<AvailableSlotDto>();

        var dayStart = date.ToDateTime(TimeOnly.MinValue);
        var dayEnd = dayStart.AddDays(1);

        var vets = await _context.Veterinarians
            .Where(v => v.VeterinarianServices.Any(vs => vs.ClinicServiceId == clinicServiceId))
            .Include(v => v.Availabilities)
            .Include(v => v.Appointments.Where(a =>
                a.AppointmentDateTime >= dayStart &&
                a.AppointmentDateTime < dayEnd &&
                a.Status != AppointmentStatus.Cancelled &&
                a.Status != AppointmentStatus.Rejected))
            .ToListAsync();

        var slots = new List<AvailableSlotDto>();
        var duration = TimeSpan.FromMinutes(service.DurationMinutes);

        foreach (var vet in vets)
        {
            var dayAvailabilities = vet.Availabilities
                .Where(a => a.DayOfWeek == date.DayOfWeek)
                .OrderBy(a => a.StartTime);

            foreach (var avail in dayAvailabilities)
            {
                var currentStart = avail.StartTime;
                while (currentStart + duration <= avail.EndTime)
                {
                    var slotStart = date.ToDateTime(TimeOnly.FromTimeSpan(currentStart));
                    var slotEnd = slotStart.Add(duration);

                    bool hasConflict = vet.Appointments.Any(existing =>
                    {
                        var existingStart = existing.AppointmentDateTime;
                        var existingEnd = existingStart.AddMinutes(existing.DurationMinutes);
                        return slotStart < existingEnd && slotEnd > existingStart;
                    });

                    if (!hasConflict)
                    {
                        slots.Add(new AvailableSlotDto
                        {
                            VeterinarianId = vet.Id,
                            VeterinarianName = vet.FullName,
                            StartTime = slotStart,
                            EndTime = slotEnd
                        });
                    }

                    currentStart = currentStart.Add(duration);
                }
            }
        }

        return slots.OrderBy(s => s.StartTime).ThenBy(s => s.VeterinarianName).ToList();
    }

    public async Task<AppointmentResultDto> CreateAppointmentAsync(CreateAppointmentRequestDto request, string ownerUserId)
    {
        var pet = await _context.Pets
            .FirstOrDefaultAsync(p => p.Id == request.PetId && p.OwnerId == ownerUserId);

        if (pet is null)
            return new AppointmentResultDto { Success = false, Message = "Evcil hayvan bulunamadı veya bu işlem için yetkiniz yok." };

        var service = await _context.ClinicServices.FindAsync(request.ClinicServiceId);
        if (service is null)
            return new AppointmentResultDto { Success = false, Message = "Seçilen hizmet bulunamadı." };

        var vet = await _context.Veterinarians
            .Include(v => v.VeterinarianServices)
            .Include(v => v.Availabilities)
            .FirstOrDefaultAsync(v => v.Id == request.VeterinarianId);

        if (vet is null || !vet.VeterinarianServices.Any(vs => vs.ClinicServiceId == request.ClinicServiceId))
            return new AppointmentResultDto { Success = false, Message = "Seçilen veteriner hekim bu hizmeti vermemektedir." };

        var reqStart = request.AppointmentDateTime;
        var reqEnd = reqStart.AddMinutes(service.DurationMinutes);
        var startTime = reqStart.TimeOfDay;
        var endTime = reqEnd.TimeOfDay;

        bool isWithinAvailability = vet.Availabilities.Any(a =>
            a.DayOfWeek == reqStart.DayOfWeek &&
            startTime >= a.StartTime &&
            endTime <= a.EndTime);

        if (!isWithinAvailability)
            return new AppointmentResultDto { Success = false, Message = "Seçilen gün ve saat veteriner hekimin çalışma aralığı dışındadır." };

        var dayStart = reqStart.Date;
        var dayEnd = dayStart.AddDays(1);

        var existingAppointments = await _context.Appointments
            .Where(a => a.VeterinarianId == request.VeterinarianId &&
                        a.AppointmentDateTime >= dayStart &&
                        a.AppointmentDateTime < dayEnd &&
                        a.Status != AppointmentStatus.Cancelled &&
                        a.Status != AppointmentStatus.Rejected)
            .ToListAsync();

        bool hasConflict = existingAppointments.Any(a =>
            reqStart < a.AppointmentDateTime.AddMinutes(a.DurationMinutes) &&
            reqEnd > a.AppointmentDateTime);

        if (hasConflict)
            return new AppointmentResultDto { Success = false, Message = "Seçilen saat aralığında hekimin başka bir randevusu ile çakışma var." };

        var appointment = new Appointment
        {
            PetId = pet.Id,
            VeterinarianId = vet.Id,
            ClinicServiceId = service.Id,
            AppointmentDateTime = reqStart,
            DurationMinutes = service.DurationMinutes,
            Price = service.Price,
            Status = AppointmentStatus.Pending,
            CreatedAt = DateTime.UtcNow
        };

        _context.Appointments.Add(appointment);
        await _context.SaveChangesAsync();

        return new AppointmentResultDto
        {
            Success = true,
            Message = "Randevu oluşturuldu ve onay bekliyor.",
            AppointmentId = appointment.Id,
            Status = appointment.Status
        };
    }

    public async Task<AppointmentResultDto> UpdateStatusAsync(int appointmentId, AppointmentStatus newStatus, string actorUserId, bool isAdmin)
    {
        var appointment = await _context.Appointments
            .Include(a => a.Veterinarian)
            .FirstOrDefaultAsync(a => a.Id == appointmentId);

        if (appointment is null)
            return new AppointmentResultDto { Success = false, Message = "Randevu bulunamadı." };

        if (!isAdmin && appointment.Veterinarian?.UserId != actorUserId)
            return new AppointmentResultDto { Success = false, Message = "Bu randevunun durumunu değiştirme yetkiniz yok." };

        appointment.Status = newStatus;
        await _context.SaveChangesAsync();

        return new AppointmentResultDto
        {
            Success = true,
            Message = "Randevu durumu güncellendi.",
            AppointmentId = appointment.Id,
            Status = appointment.Status
        };
    }

    public async Task<AppointmentResultDto> AddExaminationNoteAsync(int appointmentId, string note, string veterinarianUserId)
    {
        if (string.IsNullOrWhiteSpace(note))
            return new AppointmentResultDto { Success = false, Message = "Muayene notu boş bırakılamaz." };

        var appointment = await _context.Appointments
            .Include(a => a.Veterinarian)
            .FirstOrDefaultAsync(a => a.Id == appointmentId);

        if (appointment is null)
            return new AppointmentResultDto { Success = false, Message = "Randevu bulunamadı." };

        if (appointment.Veterinarian?.UserId != veterinarianUserId)
            return new AppointmentResultDto { Success = false, Message = "Yalnızca ilgili veteriner hekim muayene notu girebilir." };

        appointment.ExaminationNote = note.Trim();
        if (appointment.Status == AppointmentStatus.Approved)
            appointment.Status = AppointmentStatus.Completed;

        await _context.SaveChangesAsync();

        return new AppointmentResultDto
        {
            Success = true,
            Message = "Muayene notu kaydedildi.",
            AppointmentId = appointment.Id,
            Status = appointment.Status
        };
    }
}
