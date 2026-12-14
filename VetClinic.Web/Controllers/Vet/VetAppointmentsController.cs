using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetClinic.Web.Data;
using VetClinic.Web.Models.Enums;
using VetClinic.Web.Models.ViewModels;
using VetClinic.Web.Services.Interfaces;

namespace VetClinic.Web.Controllers.Vet;

[Authorize(Roles = $"{SeedData.RoleVet},{SeedData.RoleAdmin}")]
public class VetAppointmentsController(
    ApplicationDbContext db,
    IAppointmentService appointmentService) : Controller
{
    private string CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    private bool IsAdmin => User.IsInRole(SeedData.RoleAdmin);

    public async Task<IActionResult> Index()
    {
        var query = db.Appointments
            .Include(a => a.Pet).ThenInclude(p => p.Owner)
            .Include(a => a.Service)
            .Include(a => a.Veterinarian)
            .AsQueryable();

        if (!IsAdmin)
            query = query.Where(a => a.Veterinarian.UserId == CurrentUserId);

        var list = await query
            .OrderByDescending(a => a.StartAt)
            .ToListAsync();

        return View(list);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Approve(int id)
    {
        var res = await appointmentService.UpdateStatusAsync(CurrentUserId, IsAdmin, id, AppointmentStatus.Approved);
        TempData[res.Succeeded ? "Success" : "Error"] = res.Succeeded ? "Randevu onaylandı." : res.ErrorMessage;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject(int id)
    {
        var res = await appointmentService.UpdateStatusAsync(CurrentUserId, IsAdmin, id, AppointmentStatus.Rejected);
        TempData[res.Succeeded ? "Success" : "Error"] = res.Succeeded ? "Randevu reddedildi." : res.ErrorMessage;
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = SeedData.RoleVet)]
    [HttpGet]
    public async Task<IActionResult> Complete(int id)
    {
        var ap = await db.Appointments
            .Include(a => a.Pet).ThenInclude(p => p.Owner)
            .Include(a => a.Service)
            .Include(a => a.Veterinarian)
            .FirstOrDefaultAsync(a => a.Id == id);

        if (ap is null) return NotFound();
        if (ap.Veterinarian.UserId != CurrentUserId) return Forbid();
        if (ap.Status != AppointmentStatus.Approved)
        {
            TempData["Error"] = "Yalnızca onaylanmış randevular tamamlanabilir.";
            return RedirectToAction(nameof(Index));
        }
        if (ap.StartAt.Date > DateTime.Today)
        {
            TempData["Error"] = "Randevu günü gelmeden muayene notu girilemez.";
            return RedirectToAction(nameof(Index));
        }

        return View(new CompleteAppointmentViewModel
        {
            AppointmentId = ap.Id,
            PetName = $"{ap.Pet.Name} ({ap.Pet.Species})",
            OwnerName = ap.Pet.Owner.FullName,
            ServiceName = ap.Service.Name,
            StartAt = ap.StartAt
        });
    }

    [Authorize(Roles = SeedData.RoleVet)]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Complete(CompleteAppointmentViewModel vm)
    {
        if (!ModelState.IsValid) return View(vm);

        var res = await appointmentService.CompleteWithNoteAsync(
            CurrentUserId,
            vm.AppointmentId,
            vm.ExaminationNote,
            vm.VaccineName,
            vm.NextDoseDate);

        if (!res.Succeeded)
        {
            ModelState.AddModelError(string.Empty, res.ErrorMessage!);
            return View(vm);
        }

        TempData["Success"] = string.IsNullOrWhiteSpace(vm.VaccineName)
            ? "Muayene notu kaydedildi ve randevu tamamlandı."
            : "Muayene notu ve aşı kaydı birlikte kaydedildi.";
        return RedirectToAction(nameof(Index));
    }
}