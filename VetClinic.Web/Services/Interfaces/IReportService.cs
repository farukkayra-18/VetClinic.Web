using VetClinic.Web.Models.DTOs;

namespace VetClinic.Web.Services.Interfaces;

public interface IReportService
{
    Task<List<VetSummaryDto>> GetVeterinariansAsync(string? specialization, int? serviceId);
    Task<List<ServiceRevenueDto>> GetRevenueByServiceAsync(DateOnly? from, DateOnly? to, int? clinicId = null);
}
