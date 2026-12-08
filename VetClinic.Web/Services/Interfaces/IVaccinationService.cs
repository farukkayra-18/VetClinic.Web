using VetClinic.Web.Models.DTOs;

namespace VetClinic.Web.Services.Interfaces;

public interface IVaccinationService
{
    Task<ServiceResult<PetVaccineTimelineDto>> GetPetVaccinesByIdAsync(int petId, string requesterUserId, bool isAdminOrVet);
    Task<ServiceResult<PetVaccineTimelineDto>> GetPetVaccinesByNameForOwnerAsync(string ownerUserId, string petName);
}