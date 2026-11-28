using System.ComponentModel.DataAnnotations;

namespace VetClinic.Web.Models.Entities;

public class Pet
{
    public int Id { get; set; }

    [Required]
    public string OwnerId { get; set; } = string.Empty;

    [Required, StringLength(80)]
    public string Name { get; set; } = string.Empty;

    [Required, StringLength(50)]
    public string Species { get; set; } = string.Empty;

    [Required, StringLength(80)]
    public string Breed { get; set; } = string.Empty;

    public DateOnly BirthDate { get; set; }

    [Range(0.1, 200)]
    public decimal WeightKg { get; set; }

    [StringLength(260)]
    public string? PhotoPath { get; set; }

    public ApplicationUser Owner { get; set; } = null!;
    public ICollection<VaccinationRecord> Vaccinations { get; set; } = new List<VaccinationRecord>();
    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
}