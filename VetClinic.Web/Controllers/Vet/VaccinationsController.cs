using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VetClinic.Web.Data;
using VetClinic.Web.Models.Entities;
using VetClinic.Web.Models.ViewModels;

namespace VetClinic.Web.Controllers.Vet;

[Authorize(Roles = SeedData.RoleVet)]
public class VaccinationsController(ApplicationDbContext db) : Controller
{
    public async Task<IActionResult> Index(string? search)
    {
        ViewData["Search"] = search;

        var query = db.VaccinationRecords
            .Include(v => v.Pet).ThenInclude(p => p.Owner)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(v =>
                v.Pet.Name.ToLower().Contains(term) ||
                v.Pet.Owner.FullName.ToLower().Contains(term) ||
                v.VaccineName.ToLower().Contains(term));
        }

        var list = await query
            .OrderByDescending(v => v.AdministeredDate)
            .ToListAsync();

        return View(list);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        // id = PetId: Seçilen hastanın profili ve tüm aşı geçmişini getirir
        var pet = await db.Pets
            .Include(p => p.Owner)
            .Include(p => p.Vaccinations.OrderByDescending(v => v.AdministeredDate))
            .FirstOrDefaultAsync(p => p.Id == id);

        if (pet is null) return NotFound();
        return View(pet);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var vm = new VaccinationRecordViewModel { Pets = await GetPetSelectListAsync() };
        if (vm.Pets.Count == 0)
        {
            TempData["Error"] = "Aşı kaydı ekleyebilmek için sistemde kayıtlı en az bir evcil hayvan olmalıdır.";
            return RedirectToAction(nameof(Index));
        }
        return View(vm);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(VaccinationRecordViewModel vm)
    {
        if (!ModelState.IsValid)
        {
            vm.Pets = await GetPetSelectListAsync();
            return View(vm);
        }

        db.VaccinationRecords.Add(new VaccinationRecord
        {
            PetId = vm.PetId,
            VaccineName = vm.VaccineName.Trim(),
            AdministeredDate = vm.AdministeredDate,
            NextDoseDate = vm.NextDoseDate,
            Notes = vm.Notes?.Trim()
        });

        await db.SaveChangesAsync();
        TempData["Success"] = "Aşı kaydı oluşturuldu. Hayvan sahibinin profilinde görünecektir.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var record = await db.VaccinationRecords.FindAsync(id);
        if (record is null) return NotFound();

        return View(new VaccinationRecordViewModel
        {
            Id = record.Id,
            PetId = record.PetId,
            VaccineName = record.VaccineName,
            AdministeredDate = record.AdministeredDate,
            NextDoseDate = record.NextDoseDate,
            Notes = record.Notes,
            Pets = await GetPetSelectListAsync()
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, VaccinationRecordViewModel vm)
    {
        if (id != vm.Id) return BadRequest();
        if (!ModelState.IsValid)
        {
            vm.Pets = await GetPetSelectListAsync();
            return View(vm);
        }

        var record = await db.VaccinationRecords.FindAsync(id);
        if (record is null) return NotFound();

        record.PetId = vm.PetId;
        record.VaccineName = vm.VaccineName.Trim();
        record.AdministeredDate = vm.AdministeredDate;
        record.NextDoseDate = vm.NextDoseDate;
        record.Notes = vm.Notes?.Trim();

        await db.SaveChangesAsync();
        TempData["Success"] = "Aşı kaydı güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var record = await db.VaccinationRecords.FindAsync(id);
        if (record is null) return NotFound();

        db.VaccinationRecords.Remove(record);
        await db.SaveChangesAsync();
        TempData["Success"] = "Aşı kaydı silindi.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<List<SelectListItem>> GetPetSelectListAsync()
    {
        return await db.Pets
            .Include(p => p.Owner)
            .OrderBy(p => p.Name)
            .Select(p => new SelectListItem
            {
                Value = p.Id.ToString(),
                Text = $"{p.Name} ({p.Species}) — Sahibi: {p.Owner.FullName}"
            })
            .ToListAsync();
    }
}