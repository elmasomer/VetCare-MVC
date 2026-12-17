namespace VetCare.Web.Models.Enums;

public static class AppointmentStatusExtensions
{
    public static string ToTurkish(this AppointmentStatus status) => status switch
    {
        AppointmentStatus.Pending => "Bekliyor",
        AppointmentStatus.Approved => "Onaylandı",
        AppointmentStatus.Rejected => "Reddedildi",
        AppointmentStatus.Completed => "Tamamlandı",
        AppointmentStatus.Cancelled => "İptal Edildi",
        _ => status.ToString()
    };

    public static string ToBadgeClass(this AppointmentStatus status) => status switch
    {
        AppointmentStatus.Pending => "bg-warning text-dark",
        AppointmentStatus.Approved => "bg-primary",
        AppointmentStatus.Rejected => "bg-danger",
        AppointmentStatus.Completed => "bg-success",
        AppointmentStatus.Cancelled => "bg-secondary",
        _ => "bg-secondary"
    };
}
