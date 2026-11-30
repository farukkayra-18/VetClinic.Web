using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetClinic.Web.Data;
using VetClinic.Web.Models.Entities;
using VetClinic.Web.Models.ViewModels;

namespace VetClinic.Web.Controllers.Admin;

[Authorize(Roles = SeedData.RoleAdmin)]
public class ClinicsController(ApplicationDbContext db) : Controller
{
    public async Task<IActionResult> Index()
    {
        var list = await db.Clinics
            .Include(c => c.Services)
            .Include(c => c.Veterinarians)
            .OrderBy(c => c.Name)
            .ToListAsync();
        return View(list);
    }

    [HttpGet]
    public IActionResult Create() => View(new ClinicViewModel());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ClinicViewModel vm)
    {
        if (!ModelState.IsValid) return View(vm);

        db.Clinics.Add(new Clinic
        {
            Name = vm.Name.Trim(),
            Address = vm.Address.Trim(),
            Phone = vm.Phone.Trim(),
            OpeningTime = vm.OpeningTime,
            ClosingTime = vm.ClosingTime
        });

        await db.SaveChangesAsync();
        TempData["Success"] = "Klinik başarıyla eklendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var clinic = await db.Clinics.FindAsync(id);
        if (clinic is null) return NotFound();

        return View(new ClinicViewModel
        {
            Id = clinic.Id,
            Name = clinic.Name,
            Address = clinic.Address,
            Phone = clinic.Phone,
            OpeningTime = clinic.OpeningTime,
            ClosingTime = clinic.ClosingTime
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, ClinicViewModel vm)
    {
        if (id != vm.Id) return BadRequest();
        if (!ModelState.IsValid) return View(vm);

        var clinic = await db.Clinics.FindAsync(id);
        if (clinic is null) return NotFound();

        clinic.Name = vm.Name.Trim();
        clinic.Address = vm.Address.Trim();
        clinic.Phone = vm.Phone.Trim();
        clinic.OpeningTime = vm.OpeningTime;
        clinic.ClosingTime = vm.ClosingTime;

        await db.SaveChangesAsync();
        TempData["Success"] = "Klinik bilgileri güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var clinic = await db.Clinics
            .Include(c => c.Services)
            .Include(c => c.Veterinarians)
            .FirstOrDefaultAsync(c => c.Id == id);

        if (clinic is null) return NotFound();

        if (clinic.Services.Count > 0 || clinic.Veterinarians.Count > 0)
        {
            TempData["Error"] = "Bu kliniğe bağlı hizmet veya veteriner bulunduğu için silinemez.";
            return RedirectToAction(nameof(Index));
        }

        db.Clinics.Remove(clinic);
        await db.SaveChangesAsync();
        TempData["Success"] = "Klinik silindi.";
        return RedirectToAction(nameof(Index));
    }
}
