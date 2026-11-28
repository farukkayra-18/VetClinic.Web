using System.ComponentModel.DataAnnotations;
using VetClinic.Web.Models.Enums;

namespace VetClinic.Web.Models.Entities;

public class Appointment
{
    public int Id { get; set; }
    public int PetId { get; set; }
    public int VeterinarianId { get; set; }
    public int ServiceId { get; set; }

    public DateTime StartAt { get; set; }
    public DateTime EndAt { get; set; }

    public int DurationMinutesSnapshot { get; set; }
    public decimal PriceSnapshot { get; set; }

    public AppointmentStatus Status { get; set; } = AppointmentStatus.Pending;

    [StringLength(1000)]
    public string? ExaminationNote { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Pet Pet { get; set; } = null!;
    public Veterinarian Veterinarian { get; set; } = null!;
    public Service Service { get; set; } = null!;
}