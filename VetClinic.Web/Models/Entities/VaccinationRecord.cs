using System.ComponentModel.DataAnnotations;

namespace VetClinic.Web.Models.Entities;

public class VaccinationRecord
{
    public int Id { get; set; }
    public int PetId { get; set; }

    [Required, StringLength(120)]
    public string VaccineName { get; set; } = string.Empty;

    public DateOnly AdministeredDate { get; set; }
    public DateOnly? NextDoseDate { get; set; }

    [StringLength(300)]
    public string? Notes { get; set; }

    public Pet Pet { get; set; } = null!;
}