using System.ComponentModel.DataAnnotations;

namespace VetClinic.Web.Models.Entities;

public class Clinic
{
    public int Id { get; set; }

    [Required, StringLength(120)]
    public string Name { get; set; } = string.Empty;

    [Required, StringLength(250)]
    public string Address { get; set; } = string.Empty;

    [Required, StringLength(20)]
    public string Phone { get; set; } = string.Empty;

    public TimeOnly OpeningTime { get; set; } = new(9, 0);
    public TimeOnly ClosingTime { get; set; } = new(18, 0);

    public ICollection<Service> Services { get; set; } = new List<Service>();
    public ICollection<Veterinarian> Veterinarians { get; set; } = new List<Veterinarian>();
}