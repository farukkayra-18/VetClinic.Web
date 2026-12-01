using System.ComponentModel.DataAnnotations;
using VetClinic.Web.Models.Entities;

namespace VetClinic.Web.Models.ViewModels;

public class AvailabilityViewModel : IValidatableObject
{
    public int VeterinarianId { get; set; }
    public string VeterinarianName { get; set; } = string.Empty;
    public string ClinicHoursInfo { get; set; } = string.Empty;

    [Required]
    [Display(Name = "Gün")]
    public DayOfWeek DayOfWeek { get; set; } = DayOfWeek.Monday;

    [Required]
    [Display(Name = "Başlangıç Saati")]
    public TimeOnly StartTime { get; set; } = new(9, 0);

    [Required]
    [Display(Name = "Bitiş Saati")]
    public TimeOnly EndTime { get; set; } = new(17, 0);

    public List<VeterinarianAvailability> ExistingSlots { get; set; } = [];

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (EndTime <= StartTime)
        {
            yield return new ValidationResult(
                "Bitiş saati, başlangıç saatinden sonra olmalıdır.",
                [nameof(EndTime)]);
        }
    }
}