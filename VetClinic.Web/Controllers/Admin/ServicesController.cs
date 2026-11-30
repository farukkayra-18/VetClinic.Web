using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VetClinic.Web.Data;
using VetClinic.Web.Models.Entities;
using VetClinic.Web.Models.ViewModels;

namespace VetClinic.Web.Controllers.Admin;

[Authorize(Roles = SeedData.RoleAdmin)]
public class ServicesController(ApplicationDbContext db) : Controller
{
    public async Task<IActionResult> Index()
    {
        var list = await db.Services
            .Include(s => s.Clinic)
            .OrderBy(s => s.Clinic.Name)
            .ThenBy(s => s.Name)
            .ToListAsync();
        return View(list);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var vm = new ServiceViewModel { Clinics = await GetClinicSelectListAsync() };
        if (vm.Clinics.Count == 0)
        {
            TempData["Error"] = "Hizmet eklemeden önce en az bir klinik tanımlamalısınız.";
            return RedirectToAction("Create", "Clinics");
        }
        return View(vm);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ServiceViewModel vm)
    {
        if (!ModelState.IsValid)
        {
            vm.Clinics = await GetClinicSelectListAsync();
            return View(vm);
        }

        db.Services.Add(new Service
        {
            ClinicId = vm.ClinicId,
            Name = vm.Name.Trim(),
            Description = vm.Description?.Trim(),
            DurationMinutes = vm.DurationMinutes,
            Price = vm.Price,
            IsActive = vm.IsActive
        });

        await db.SaveChangesAsync();
        TempData["Success"] = "Hizmet başarıyla eklendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var service = await db.Services.FindAsync(id);
        if (service is null) return NotFound();

        return View(new ServiceViewModel
        {
            Id = service.Id,
            ClinicId = service.ClinicId,
            Name = service.Name,
            Description = service.Description,
            DurationMinutes = service.DurationMinutes,
            Price = service.Price,
            IsActive = service.IsActive,
            Clinics = await GetClinicSelectListAsync()
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, ServiceViewModel vm)
    {
        if (id != vm.Id) return BadRequest();
        if (!ModelState.IsValid)
        {
            vm.Clinics = await GetClinicSelectListAsync();
            return View(vm);
        }

        var service = await db.Services.FindAsync(id);
        if (service is null) return NotFound();

        service.ClinicId = vm.ClinicId;
        service.Name = vm.Name.Trim();
        service.Description = vm.Description?.Trim();
        service.DurationMinutes = vm.DurationMinutes;
        service.Price = vm.Price;
        service.IsActive = vm.IsActive;

        await db.SaveChangesAsync();
        TempData["Success"] = "Hizmet bilgileri güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var service = await db.Services
            .Include(s => s.Appointments)
            .FirstOrDefaultAsync(s => s.Id == id);

        if (service is null) return NotFound();

        if (service.Appointments.Count > 0)
        {
            TempData["Error"] = "Bu hizmete ait randevu kayıtları olduğu için silinemez; pasif yapabilirsiniz.";
            return RedirectToAction(nameof(Index));
        }

        db.Services.Remove(service);
        await db.SaveChangesAsync();
        TempData["Success"] = "Hizmet silindi.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<List<SelectListItem>> GetClinicSelectListAsync()
    {
        return await db.Clinics
            .OrderBy(c => c.Name)
            .Select(c => new SelectListItem { Value = c.Id.ToString(), Text = c.Name })
            .ToListAsync();
    }
}