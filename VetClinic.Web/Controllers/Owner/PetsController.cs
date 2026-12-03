using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetClinic.Web.Data;
using VetClinic.Web.Models.Entities;
using VetClinic.Web.Models.ViewModels;

namespace VetClinic.Web.Controllers.Owner;

[Authorize(Roles = SeedData.RoleMember)]
public class PetsController(
    ApplicationDbContext db,
    IWebHostEnvironment env) : Controller
{
    private static readonly string[] AllowedExtensions = [".jpg", ".jpeg", ".png", ".webp"];
    private const long MaxPhotoBytes = 2 * 1024 * 1024; // 2 MB

    private string CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    public async Task<IActionResult> Index()
    {
        var list = await db.Pets
            .Where(p => p.OwnerId == CurrentUserId)
            .Include(p => p.Vaccinations)
            .OrderBy(p => p.Name)
            .ToListAsync();
        return View(list);
    }

    public async Task<IActionResult> Details(int id)
    {
        var pet = await db.Pets
            .Include(p => p.Vaccinations.OrderByDescending(v => v.AdministeredDate))
            .FirstOrDefaultAsync(p => p.Id == id);

        if (pet is null) return NotFound();
        if (pet.OwnerId != CurrentUserId) return Forbid(); // IDOR koruması

        return View(pet);
    }

    [HttpGet]
    public IActionResult Create() => View(new PetViewModel());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(PetViewModel vm)
    {
        string? photoPath = await ValidateAndSavePhotoAsync(vm.PhotoFile);
        if (!ModelState.IsValid) return View(vm);

        db.Pets.Add(new Pet
        {
            OwnerId = CurrentUserId,
            Name = vm.Name.Trim(),
            Species = vm.Species.Trim(),
            Breed = vm.Breed.Trim(),
            BirthDate = vm.BirthDate,
            WeightKg = vm.WeightKg,
            PhotoPath = photoPath
        });

        await db.SaveChangesAsync();
        TempData["Success"] = $"{vm.Name} başarıyla kaydedildi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var pet = await db.Pets.FindAsync(id);
        if (pet is null) return NotFound();
        if (pet.OwnerId != CurrentUserId) return Forbid();

        return View(new PetViewModel
        {
            Id = pet.Id,
            Name = pet.Name,
            Species = pet.Species,
            Breed = pet.Breed,
            BirthDate = pet.BirthDate,
            WeightKg = pet.WeightKg,
            ExistingPhotoPath = pet.PhotoPath
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, PetViewModel vm)
    {
        if (id != vm.Id) return BadRequest();

        var pet = await db.Pets.FindAsync(id);
        if (pet is null) return NotFound();
        if (pet.OwnerId != CurrentUserId) return Forbid();

        string? newPhotoPath = await ValidateAndSavePhotoAsync(vm.PhotoFile);
        if (!ModelState.IsValid)
        {
            vm.ExistingPhotoPath = pet.PhotoPath;
            return View(vm);
        }

        pet.Name = vm.Name.Trim();
        pet.Species = vm.Species.Trim();
        pet.Breed = vm.Breed.Trim();
        pet.BirthDate = vm.BirthDate;
        pet.WeightKg = vm.WeightKg;

        if (newPhotoPath is not null)
        {
            DeletePhotoFile(pet.PhotoPath);
            pet.PhotoPath = newPhotoPath;
        }

        await db.SaveChangesAsync();
        TempData["Success"] = "Evcil hayvan bilgileri güncellendi.";
        return RedirectToAction(nameof(Details), new { id = pet.Id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var pet = await db.Pets
            .Include(p => p.Appointments)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (pet is null) return NotFound();
        if (pet.OwnerId != CurrentUserId) return Forbid();

        if (pet.Appointments.Count > 0)
        {
            TempData["Error"] = "Bu hayvana ait randevu kayıtları bulunduğu için silinemez.";
            return RedirectToAction(nameof(Index));
        }

        DeletePhotoFile(pet.PhotoPath);
        db.Pets.Remove(pet);
        await db.SaveChangesAsync();
        TempData["Success"] = "Evcil hayvan kaydı silindi.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<string?> ValidateAndSavePhotoAsync(IFormFile? file)
    {
        if (file is null || file.Length == 0) return null;

        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!AllowedExtensions.Contains(ext))
        {
            ModelState.AddModelError(nameof(PetViewModel.PhotoFile), "Yalnızca .jpg, .jpeg, .png veya .webp yükleyebilirsiniz.");
            return null;
        }
        if (file.Length > MaxPhotoBytes)
        {
            ModelState.AddModelError(nameof(PetViewModel.PhotoFile), "Fotoğraf boyutu en fazla 2 MB olabilir.");
            return null;
        }

        var folder = Path.Combine(env.WebRootPath, "uploads", "pets");
        Directory.CreateDirectory(folder);

        var fileName = $"{Guid.NewGuid():N}{ext}";
        var fullPath = Path.Combine(folder, fileName);
        await using var stream = new FileStream(fullPath, FileMode.Create);
        await file.CopyToAsync(stream);

        return $"/uploads/pets/{fileName}";
    }

    private void DeletePhotoFile(string? relativePath)
    {
        if (string.IsNullOrWhiteSpace(relativePath)) return;
        var fullPath = Path.Combine(env.WebRootPath, relativePath.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
        if (System.IO.File.Exists(fullPath))
            System.IO.File.Delete(fullPath);
    }
}