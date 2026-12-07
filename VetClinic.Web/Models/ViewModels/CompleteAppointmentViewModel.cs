using System.ComponentModel.DataAnnotations;

namespace VetClinic.Web.Models.ViewModels;

public class CompleteAppointmentViewModel
{
    public int AppointmentId { get; set; }
    public string PetName { get; set; } = string.Empty;
    public string OwnerName { get; set; } = string.Empty;
    public string ServiceName { get; set; } = string.Empty;
    public DateTime StartAt { get; set; }

    [Required(ErrorMessage = "Muayene notu zorunludur.")]
    [StringLength(1000)]
    [Display(Name = "Muayene Notu / Rapor")]
    public string ExaminationNote { get; set; } = string.Empty;

    [StringLength(120)]
    [Display(Name = "Yapılan Aşı Adı (İsteğe Bağlı)")]
    public string? VaccineName { get; set; }

    [Display(Name = "Bir Sonraki Doz Tarihi (İsteğe Bağlı)")]
    public DateOnly? NextDoseDate { get; set; }
}