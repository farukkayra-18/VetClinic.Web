using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VetClinic.Web.Data;
using VetClinic.Web.Models.Entities;
using VetClinic.Web.Models.ViewModels;

namespace VetClinic.Web.Controllers.Admin;

[Authorize]
public class VeterinariansController(
    ApplicationDbContext db,
    UserManager<ApplicationUser> userManager) : Controller
{
    [Authorize(Roles = SeedData.RoleAdmin)]
    public async Task<IActionResult> Index()
    {
        var list = await db.Veterinarians
            .Include(v => v.Clinic)
            .Include(v => v.User)
            .Include(v => v.VeterinarianServices).ThenInclude(vs => vs.Service)
            .Include(v => v.Availabilities)
            .OrderBy(v => v.FullName)
            .ToListAsync();

        return View(list);
    }

    [HttpGet]
    [Authorize(Roles = SeedData.RoleAdmin)]
    public async Task<IActionResult> Create()
    {
        var vm = new VeterinarianViewModel();
        await FillDropdownsAsync(vm);

        if (vm.Clinics.Count == 0)
        {
            TempData["Error"] = "Veteriner eklemeden önce en az bir klinik tanımlamalısınız.";
            return RedirectToAction("Create", "Clinics");
        }
        return View(vm);
    }

    [HttpPost, ValidateAntiForgeryToken]
    [Authorize(Roles = SeedData.RoleAdmin)]
    public async Task<IActionResult> Create(VeterinarianViewModel vm)
    {
        if (string.IsNullOrWhiteSpace(vm.Email))
            ModelState.AddModelError(nameof(vm.Email), "Hekim giriş e-postası zorunludur.");
        if (string.IsNullOrWhiteSpace(vm.Password))
            ModelState.AddModelError(nameof(vm.Password), "Hekim geçici şifresi zorunludur.");

        if (!ModelState.IsValid)
        {
            await FillDropdownsAsync(vm);
            return View(vm);
        }

        // 1. Hekim için Identity hesabı oluştur ve Veterinarian rolünü ata
        var vetUser = new ApplicationUser
        {
            UserName = vm.Email!.Trim(),
            Email = vm.Email.Trim(),
            FullName = vm.FullName.Trim(),
            EmailConfirmed = true
        };

        var userResult = await userManager.CreateAsync(vetUser, vm.Password!);
        if (!userResult.Succeeded)
        {
            foreach (var err in userResult.Errors)
                ModelState.AddModelError(string.Empty, err.Description);
            await FillDropdownsAsync(vm);
            return View(vm);
        }

        await userManager.AddToRoleAsync(vetUser, SeedData.RoleVet);

        // 2. Veteriner kaydını ve seçili hizmetleri (N-N) kaydet
        var vet = new Veterinarian
        {
            ClinicId = vm.ClinicId,
            UserId = vetUser.Id,
            FullName = vm.FullName.Trim(),
            Specialization = vm.Specialization.Trim(),
            Bio = vm.Bio?.Trim(),
            VeterinarianServices = vm.SelectedServiceIds
                .Distinct()
                .Select(sid => new VeterinarianService { ServiceId = sid })
                .ToList()
        };

        db.Veterinarians.Add(vet);
        await db.SaveChangesAsync();

        TempData["Success"] = $"{vet.FullName} sisteme eklendi ve giriş hesabı oluşturuldu.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    [Authorize(Roles = SeedData.RoleAdmin)]
    public async Task<IActionResult> Edit(int id)
    {
        var vet = await db.Veterinarians
            .Include(v => v.VeterinarianServices)
            .FirstOrDefaultAsync(v => v.Id == id);
        if (vet is null) return NotFound();

        var vm = new VeterinarianViewModel
        {
            Id = vet.Id,
            ClinicId = vet.ClinicId,
            FullName = vet.FullName,
            Specialization = vet.Specialization,
            Bio = vet.Bio,
            SelectedServiceIds = vet.VeterinarianServices.Select(vs => vs.ServiceId).ToList()
        };
        await FillDropdownsAsync(vm);
        return View(vm);
    }

    [HttpPost, ValidateAntiForgeryToken]
    [Authorize(Roles = SeedData.RoleAdmin)]
    public async Task<IActionResult> Edit(int id, VeterinarianViewModel vm)
    {
        if (id != vm.Id) return BadRequest();
        if (!ModelState.IsValid)
        {
            await FillDropdownsAsync(vm);
            return View(vm);
        }

        var vet = await db.Veterinarians
            .Include(v => v.VeterinarianServices)
            .FirstOrDefaultAsync(v => v.Id == id);
        if (vet is null) return NotFound();

        vet.ClinicId = vm.ClinicId;
        vet.FullName = vm.FullName.Trim();
        vet.Specialization = vm.Specialization.Trim();
        vet.Bio = vm.Bio?.Trim();

        // Çoka-çok hizmet listesini güncelle
        vet.VeterinarianServices.Clear();
        foreach (var sid in vm.SelectedServiceIds.Distinct())
            vet.VeterinarianServices.Add(new VeterinarianService { VeterinarianId = vet.Id, ServiceId = sid });

        await db.SaveChangesAsync();
        TempData["Success"] = "Veteriner bilgileri güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    [Authorize(Roles = SeedData.RoleAdmin)]
    public async Task<IActionResult> Delete(int id)
    {
        var vet = await db.Veterinarians
            .Include(v => v.Appointments)
            .FirstOrDefaultAsync(v => v.Id == id);
        if (vet is null) return NotFound();

        if (vet.Appointments.Count > 0)
        {
            TempData["Error"] = "Bu hekime ait randevu kayıtları bulunduğu için silinemez.";
            return RedirectToAction(nameof(Index));
        }

        db.Veterinarians.Remove(vet);
        await db.SaveChangesAsync();
        TempData["Success"] = "Veteriner kaydı silindi.";
        return RedirectToAction(nameof(Index));
    }

    // --- MÜSAİTLİK SAATLERİ (Hem Admin hem de ilgili Veteriner erişebilir) ---

    [Authorize(Roles = $"{SeedData.RoleAdmin},{SeedData.RoleVet}")]
    [HttpGet]
    public async Task<IActionResult> MyAvailability()
    {
        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var vet = await db.Veterinarians.FirstOrDefaultAsync(v => v.UserId == currentUserId);
        if (vet is null) return NotFound("Hesabınıza bağlı bir veteriner profili bulunamadı.");

        return RedirectToAction(nameof(Availability), new { id = vet.Id });
    }

    [Authorize(Roles = $"{SeedData.RoleAdmin},{SeedData.RoleVet}")]
    [HttpGet]
    public async Task<IActionResult> Availability(int id)
    {
        var vet = await LoadAuthorizedVetAsync(id);
        if (vet is null) return Forbid();

        return View(BuildAvailabilityVm(vet));
    }

    [Authorize(Roles = $"{SeedData.RoleAdmin},{SeedData.RoleVet}")]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AddAvailability(AvailabilityViewModel vm)
    {
        var vet = await LoadAuthorizedVetAsync(vm.VeterinarianId);
        if (vet is null) return Forbid();

        // Klinik çalışma saatleri kontrolü
        if (vm.StartTime < vet.Clinic.OpeningTime || vm.EndTime > vet.Clinic.ClosingTime)
        {
            ModelState.AddModelError(string.Empty,
                $"Müsaitlik saatleri klinik çalışma aralığı ({vet.Clinic.OpeningTime:HH:mm} - {vet.Clinic.ClosingTime:HH:mm}) içinde olmalıdır.");
        }

        // Aynı gün içinde mevcut müsaitliklerle çakışma kontrolü
        bool overlaps = vet.Availabilities.Any(a =>
            a.DayOfWeek == vm.DayOfWeek &&
            vm.StartTime < a.EndTime && a.StartTime < vm.EndTime);

        if (overlaps)
        {
            ModelState.AddModelError(string.Empty, "Bu gün için seçilen saat aralığı mevcut bir mesai ile çakışıyor.");
        }

        if (!ModelState.IsValid)
        {
            var populated = BuildAvailabilityVm(vet);
            populated.DayOfWeek = vm.DayOfWeek;
            populated.StartTime = vm.StartTime;
            populated.EndTime = vm.EndTime;
            return View(nameof(Availability), populated);
        }

        db.VeterinarianAvailabilities.Add(new VeterinarianAvailability
        {
            VeterinarianId = vet.Id,
            DayOfWeek = vm.DayOfWeek,
            StartTime = vm.StartTime,
            EndTime = vm.EndTime
        });
        await db.SaveChangesAsync();

        TempData["Success"] = "Müsaitlik aralığı eklendi.";
        return RedirectToAction(nameof(Availability), new { id = vet.Id });
    }

    [Authorize(Roles = $"{SeedData.RoleAdmin},{SeedData.RoleVet}")]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteAvailability(int id, int vetId)
    {
        var vet = await LoadAuthorizedVetAsync(vetId);
        if (vet is null) return Forbid();

        var slot = vet.Availabilities.FirstOrDefault(a => a.Id == id);
        if (slot is null) return NotFound();

        db.VeterinarianAvailabilities.Remove(slot);
        await db.SaveChangesAsync();
        TempData["Success"] = "Müsaitlik aralığı silindi.";
        return RedirectToAction(nameof(Availability), new { id = vet.Id });
    }

    private async Task<Veterinarian?> LoadAuthorizedVetAsync(int vetId)
    {
        var vet = await db.Veterinarians
            .Include(v => v.Clinic)
            .Include(v => v.Availabilities)
            .FirstOrDefaultAsync(v => v.Id == vetId);

        if (vet is null) return null;
        if (User.IsInRole(SeedData.RoleAdmin)) return vet;

        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return vet.UserId == currentUserId ? vet : null;
    }

    private static AvailabilityViewModel BuildAvailabilityVm(Veterinarian vet) => new()
    {
        VeterinarianId = vet.Id,
        VeterinarianName = vet.FullName,
        ClinicHoursInfo = $"{vet.Clinic.Name} ({vet.Clinic.OpeningTime:HH:mm} - {vet.Clinic.ClosingTime:HH:mm})",
        ExistingSlots = vet.Availabilities
            .OrderBy(a => a.DayOfWeek == DayOfWeek.Sunday ? 7 : (int)a.DayOfWeek)
            .ThenBy(a => a.StartTime)
            .ToList()
    };

    private async Task FillDropdownsAsync(VeterinarianViewModel vm)
    {
        vm.Clinics = await db.Clinics
            .OrderBy(c => c.Name)
            .Select(c => new SelectListItem { Value = c.Id.ToString(), Text = c.Name })
            .ToListAsync();

        vm.AvailableServices = await db.Services
            .Where(s => s.IsActive)
            .OrderBy(s => s.Name)
            .Select(s => new SelectListItem { Value = s.Id.ToString(), Text = $"{s.Name} ({s.DurationMinutes} dk)" })
            .ToListAsync();
    }
}