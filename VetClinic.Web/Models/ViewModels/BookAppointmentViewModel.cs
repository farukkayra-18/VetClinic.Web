using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using VetClinic.Web.Models.DTOs;

namespace VetClinic.Web.Models.ViewModels;

public class BookAppointmentViewModel
{
    [Required(ErrorMessage = "Evcil hayvan seçimi zorunludur.")]
    [Display(Name = "Evcil Hayvan")]
    public int? PetId { get; set; }

    [Required(ErrorMessage = "Hizmet seçimi zorunludur.")]
    [Display(Name = "Hizmet")]
    public int? ServiceId { get; set; }

    [Required(ErrorMessage = "Tarih seçimi zorunludur.")]
    [Display(Name = "Tarih")]
    public DateOnly Date { get; set; } = DateOnly.FromDateTime(DateTime.Today.AddDays(1));

    public List<SelectListItem> Pets { get; set; } = [];
    public List<SelectListItem> Services { get; set; } = [];
    public List<AvailableSlotDto> AvailableSlots { get; set; } = [];
    public bool Searched { get; set; }
}