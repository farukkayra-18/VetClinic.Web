using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace VetClinic.Web.Models.ViewModels;

public class VaccinationRecordViewModel : IValidatableObject
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Evcil hayvan seçimi zorunludur.")]
    [Display(Name = "Evcil Hayvan")]
    public int PetId { get; set; }

    [Required(ErrorMessage = "Aşı adı zorunludur.")]
    [StringLength(120)]
    [Display(Name = "Aşı Adı")]
    public string VaccineName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Yapıldığı tarih zorunludur.")]
    [Display(Name = "Yapıldığı Tarih")]
    public DateOnly AdministeredDate { get; set; } = DateOnly.FromDateTime(DateTime.Today);

    [Display(Name = "Bir Sonraki Doz Tarihi")]
    public DateOnly? NextDoseDate { get; set; }

    [StringLength(300)]
    [Display(Name = "Notlar / Rapor")]
    public string? Notes { get; set; }

    public List<SelectListItem> Pets { get; set; } = [];

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (NextDoseDate.HasValue && NextDoseDate.Value <= AdministeredDate)
        {
            yield return new ValidationResult(
                "Bir sonraki doz tarihi, yapıldığı tarihten sonra olmalıdır.",
                [nameof(NextDoseDate)]);
        }
    }
}