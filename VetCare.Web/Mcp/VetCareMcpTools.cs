using System.ComponentModel;
using System.Globalization;
using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Text.Json;
using ModelContextProtocol.Server;
using VetCare.Web.Models.DTOs;
using VetCare.Web.Services.Interfaces;

namespace VetCare.Web.Mcp;

[McpServerToolType]
public class VetCareMcpTools
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    [McpServerTool(Name = "uygun_saatler")]
    [Description("Belirtilen hizmet ID ve tarih (yyyy-MM-dd) için müsait hekim randevu saatlerini listeler.")]
    public static async Task<string> GetAvailableSlots(
        IAppointmentService appointmentService,
        [Description("Hizmet ID")] int serviceId,
        [Description("Tarih (yyyy-MM-dd)")] string date)
    {
        if (serviceId <= 0)
            return JsonSerializer.Serialize(new { error = "Geçerli bir hizmet ID giriniz." }, JsonOptions);

        if (!DateOnly.TryParseExact(date, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedDate)
            && !DateOnly.TryParse(date, out parsedDate))
            return JsonSerializer.Serialize(new { error = "Tarih yyyy-MM-dd formatında olmalıdır." }, JsonOptions);

        if (parsedDate < DateOnly.FromDateTime(DateTime.Today))
            return JsonSerializer.Serialize(new { error = "Geçmiş tarih sorgulanamaz." }, JsonOptions);

        var slots = await appointmentService.GetAvailableSlotsAsync(serviceId, parsedDate);
        return JsonSerializer.Serialize(slots, JsonOptions);
    }

    [McpServerTool(Name = "asi_takvimi")]
    [Description("Giriş yapan kullanıcının belirtilen evcil hayvanına ait geçmiş ve yaklaşan aşı takvimini getirir.")]
    public static async Task<string> GetVaccinationCalendar(
        IPetService petService,
        IHttpContextAccessor httpContextAccessor,
        [Description("Evcil hayvanın adı (ör. Pamuk)")] string petName)
    {
        var userId = httpContextAccessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
            return JsonSerializer.Serialize(new { error = "Yetkisiz erişim." }, JsonOptions);

        if (string.IsNullOrWhiteSpace(petName))
            return JsonSerializer.Serialize(new { error = "Evcil hayvan adı boş olamaz." }, JsonOptions);

        var schedule = await petService.GetVaccinationScheduleByPetNameAsync(petName.Trim(), userId);
        if (schedule is null)
            return JsonSerializer.Serialize(new { error = "Bu ada sahip bir evcil hayvanınız bulunamadı." }, JsonOptions);

        return JsonSerializer.Serialize(schedule, JsonOptions);
    }

    [McpServerTool(Name = "randevu_olustur")]
    [Description("Giriş yapan kullanıcının evcil hayvanı için seçilen hekim, hizmet ve saatte yeni randevu oluşturur.")]
    public static async Task<string> CreateAppointment(
        IAppointmentService appointmentService,
        IHttpContextAccessor httpContextAccessor,
        [Description("Evcil hayvan ID")] int petId,
        [Description("Veteriner hekim ID")] int veterinarianId,
        [Description("Klinik hizmet ID")] int clinicServiceId,
        [Description("Randevu tarih-saati (ör. 2026-12-22T10:00:00)")] string appointmentDateTime)
    {
        var userId = httpContextAccessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
            return JsonSerializer.Serialize(new { error = "Yetkisiz erişim." }, JsonOptions);

        if (!DateTime.TryParse(appointmentDateTime, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedDt))
            return JsonSerializer.Serialize(new { error = "Tarih-saat yyyy-MM-ddTHH:mm:ss formatında olmalıdır." }, JsonOptions);

        var result = await appointmentService.CreateAppointmentAsync(new CreateAppointmentRequestDto
        {
            PetId = petId,
            VeterinarianId = veterinarianId,
            ClinicServiceId = clinicServiceId,
            AppointmentDateTime = parsedDt
        }, userId);

        return JsonSerializer.Serialize(result, JsonOptions);
    }
}
