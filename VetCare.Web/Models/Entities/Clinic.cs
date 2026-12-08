using System.ComponentModel.DataAnnotations;

namespace VetCare.Web.Models.Entities;

public class Clinic
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Klinik adı zorunludur.")]
    [StringLength(150)]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Adres zorunludur.")]
    [StringLength(300)]
    public string Address { get; set; } = string.Empty;

    [Required(ErrorMessage = "Telefon numarası zorunludur.")]
    [StringLength(20)]
    public string Phone { get; set; } = string.Empty;

    public TimeSpan OpeningTime { get; set; } = new(9, 0, 0);
    public TimeSpan ClosingTime { get; set; } = new(18, 0, 0);

    public ICollection<ClinicService> Services { get; set; } = new List<ClinicService>();
    public ICollection<Veterinarian> Veterinarians { get; set; } = new List<Veterinarian>();
}
