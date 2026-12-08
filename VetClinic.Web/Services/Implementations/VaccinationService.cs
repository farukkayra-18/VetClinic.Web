using Microsoft.EntityFrameworkCore;
using VetClinic.Web.Data;
using VetClinic.Web.Models.DTOs;
using VetClinic.Web.Models.Entities;
using VetClinic.Web.Services.Interfaces;

namespace VetClinic.Web.Services.Implementations;

public class VaccinationService(ApplicationDbContext db) : IVaccinationService
{
    public async Task<ServiceResult<PetVaccineTimelineDto>> GetPetVaccinesByIdAsync(
        int petId, string requesterUserId, bool isAdminOrVet)
    {
        var pet = await db.Pets
            .Include(p => p.Vaccinations)
            .FirstOrDefaultAsync(p => p.Id == petId);

        if (pet is null)
            return ServiceResult<PetVaccineTimelineDto>.Fail("Evcil hayvan bulunamadı.", 404);

        if (!isAdminOrVet && pet.OwnerId != requesterUserId)
            return ServiceResult<PetVaccineTimelineDto>.Fail("Bu evcil hayvanın aşı kayıtlarına erişim yetkiniz yok.", 403);

        return ServiceResult<PetVaccineTimelineDto>.Ok(BuildTimeline(pet));
    }

    public async Task<ServiceResult<PetVaccineTimelineDto>> GetPetVaccinesByNameForOwnerAsync(
        string ownerUserId, string petName)
    {
        var normalized = petName.Trim().ToLower();
        var pet = await db.Pets
            .Include(p => p.Vaccinations)
            .FirstOrDefaultAsync(p => p.OwnerId == ownerUserId && p.Name.ToLower() == normalized);

        if (pet is null)
            return ServiceResult<PetVaccineTimelineDto>.Fail($"Hesabınızda '{petName}' adında bir evcil hayvan bulunamadı.", 404);

        return ServiceResult<PetVaccineTimelineDto>.Ok(BuildTimeline(pet));
    }

    private static PetVaccineTimelineDto BuildTimeline(Pet pet)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);

        var past = pet.Vaccinations
            .OrderByDescending(v => v.AdministeredDate)
            .Select(v => new VaccineItemDto(v.Id, v.VaccineName, v.AdministeredDate, v.NextDoseDate, v.Notes))
            .ToList();

        var upcoming = pet.Vaccinations
            .Where(v => v.NextDoseDate.HasValue && v.NextDoseDate.Value >= today)
            .OrderBy(v => v.NextDoseDate)
            .Select(v => new VaccineItemDto(v.Id, v.VaccineName, v.AdministeredDate, v.NextDoseDate, v.Notes))
            .ToList();

        return new PetVaccineTimelineDto(pet.Id, pet.Name, pet.Species, past, upcoming);
    }
}