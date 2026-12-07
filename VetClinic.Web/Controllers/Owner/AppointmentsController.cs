using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VetClinic.Web.Data;
using VetClinic.Web.Models.DTOs;
using VetClinic.Web.Models.ViewModels;
using VetClinic.Web.Services.Interfaces;

namespace VetClinic.Web.Controllers.Owner;

[Authorize(Roles = SeedData.RoleMember)]
public class AppointmentsController(
    ApplicationDbContext db,
    IAvailabilityService availabilityService,
    IAppointmentService appointmentService) : Controller
{
    private string CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    public async Task<IActionResult> Index()
    {
        var list = await db.Appointments
            .Include(a => a.Pet)
            .Include(a => a.Service)
            .Include(a => a.Veterinarian)
            .Where(a => a.Pet.OwnerId == CurrentUserId)
            .OrderByDescending(a => a.StartAt)
            .ToListAsync();

        return View(list);
    }

    [HttpGet]
    public async Task<IActionResult> Create(int? petId, int? serviceId, DateOnly? date)
    {
        var vm = new BookAppointmentViewModel
        {
            PetId = petId,
            ServiceId = serviceId,
            Date = date ?? DateOnly.FromDateTime(DateTime.Today.AddDays(1))
        };

        await FillDropdownsAsync(vm);

        if (vm.Pets.Count == 0)
        {
            TempData["Error"] = "Randevu almadan önce en az bir evcil hayvan eklemelisiniz.";
            return RedirectToAction("Create", "Pets");
        }

        if (petId.HasValue && serviceId.HasValue && date.HasValue)
        {
            vm.Searched = true;
            vm.AvailableSlots = await availabilityService.GetAvailableSlotsAsync(serviceId.Value, date.Value);
        }

        return View(vm);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Book(int petId, int serviceId, int veterinarianId, DateTime startAt)
    {
        var result = await appointmentService.CreateAppointmentAsync(
            CurrentUserId,
            new CreateAppointmentDto(petId, serviceId, veterinarianId, startAt));

        if (!result.Succeeded)
        {
            TempData["Error"] = result.ErrorMessage;
            return RedirectToAction(nameof(Create), new
            {
                petId,
                serviceId,
                date = DateOnly.FromDateTime(startAt).ToString("yyyy-MM-dd")
            });
        }

        TempData["Success"] = "Randevunuz 'Bekliyor' durumunda oluşturuldu. Onaylandığında burada güncellenecektir.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id)
    {
        var result = await appointmentService.CancelByOwnerAsync(CurrentUserId, id);
        if (!result.Succeeded) TempData["Error"] = result.ErrorMessage;
        else TempData["Success"] = "Randevunuz iptal edildi.";

        return RedirectToAction(nameof(Index));
    }

    private async Task FillDropdownsAsync(BookAppointmentViewModel vm)
    {
        vm.Pets = await db.Pets
            .Where(p => p.OwnerId == CurrentUserId)
            .OrderBy(p => p.Name)
            .Select(p => new SelectListItem { Value = p.Id.ToString(), Text = $"{p.Name} ({p.Species})" })
            .ToListAsync();

        vm.Services = await db.Services
            .Where(s => s.IsActive)
            .OrderBy(s => s.Name)
            .Select(s => new SelectListItem
            {
                Value = s.Id.ToString(),
                Text = $"{s.Name} ({s.DurationMinutes} dk — {s.Price:N2} TL)"
            })
            .ToListAsync();
    }
}