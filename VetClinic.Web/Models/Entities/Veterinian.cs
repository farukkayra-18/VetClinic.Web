using System.ComponentModel.DataAnnotations;

namespace VetClinic.Web.Models.Entities;

public class Veterinarian
{
    public int Id { get; set; }
    public int ClinicId { get; set; }
    public string? UserId { get; set; }

    [Required, StringLength(100)]
    public string FullName { get; set; } = string.Empty;

    [Required, StringLength(120)]
    public string Specialization { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Bio { get; set; }

    public Clinic Clinic { get; set; } = null!;
    public ApplicationUser? User { get; set; }
    public ICollection<VeterinarianService> VeterinarianServices { get; set; } = new List<VeterinarianService>();
    public ICollection<VeterinarianAvailability> Availabilities { get; set; } = new List<VeterinarianAvailability>();
    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
}