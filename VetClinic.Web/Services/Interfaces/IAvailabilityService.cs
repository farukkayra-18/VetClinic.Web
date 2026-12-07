using VetClinic.Web.Models.DTOs;

namespace VetClinic.Web.Services.Interfaces;

public interface IAvailabilityService
{
    Task<List<AvailableSlotDto>> GetAvailableSlotsAsync(int serviceId, DateOnly date);
}