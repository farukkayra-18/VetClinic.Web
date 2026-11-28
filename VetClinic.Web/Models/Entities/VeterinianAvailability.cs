namespace VetClinic.Web.Models.Entities;

public class VeterinarianAvailability
{
    public int Id { get; set; }
    public int VeterinarianId { get; set; }

    public DayOfWeek DayOfWeek { get; set; }
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }

    public Veterinarian Veterinarian { get; set; } = null!;
}