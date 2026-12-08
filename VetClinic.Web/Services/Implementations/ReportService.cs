using Microsoft.EntityFrameworkCore;
using VetClinic.Web.Data;
using VetClinic.Web.Models.DTOs;
using VetClinic.Web.Models.Enums;
using VetClinic.Web.Services.Interfaces;

namespace VetClinic.Web.Services.Implementations;

public class ReportService(ApplicationDbContext db) : IReportService
{
    public async Task<List<VetSummaryDto>> GetVeterinariansAsync(string? specialization, int? serviceId)
    {
        var query = db.Veterinarians
            .Include(v => v.Clinic)
            .Include(v => v.VeterinarianServices).ThenInclude(vs => vs.Service)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(specialization))
        {
            var term = specialization.Trim().ToLower();
            query = query.Where(v => v.Specialization.ToLower().Contains(term));
        }

        if (serviceId.HasValue)
        {
            query = query.Where(v => v.VeterinarianServices.Any(vs => vs.ServiceId == serviceId.Value));
        }

        var vets = await query.OrderBy(v => v.FullName).ToListAsync();

        return vets.Select(v => new VetSummaryDto(
            v.Id,
            v.FullName,
            v.Specialization,
            v.Clinic.Name,
            v.VeterinarianServices.Select(vs => vs.Service.Name).OrderBy(n => n).ToList()
        )).ToList();
    }

    public async Task<List<ServiceRevenueDto>> GetRevenueByServiceAsync(DateOnly? from, DateOnly? to)
    {
        var query = db.Appointments
            .Include(a => a.Service)
            .Where(a => a.Status != AppointmentStatus.Cancelled && a.Status != AppointmentStatus.Rejected)
            .AsQueryable();

        if (from.HasValue)
        {
            var start = from.Value.ToDateTime(TimeOnly.MinValue);
            query = query.Where(a => a.StartAt >= start);
        }

        if (to.HasValue)
        {
            var end = to.Value.AddDays(1).ToDateTime(TimeOnly.MinValue);
            query = query.Where(a => a.StartAt < end);
        }

        // SQLite decimal SUM kısıtına takılmamak için hafif projeksiyonu çekip LINQ ile grupluyoruz
        var rows = await query
            .Select(a => new
            {
                a.ServiceId,
                ServiceName = a.Service.Name,
                a.Status,
                a.PriceSnapshot
            })
            .ToListAsync();

        return rows
            .GroupBy(r => new { r.ServiceId, r.ServiceName })
            .Select(g => new ServiceRevenueDto(
                g.Key.ServiceId,
                g.Key.ServiceName,
                TotalAppointments: g.Count(),
                CompletedAppointments: g.Count(x => x.Status == AppointmentStatus.Completed),
                TotalRevenue: g.Sum(x => x.PriceSnapshot)))
            .OrderByDescending(x => x.TotalRevenue)
            .ToList();
    }
}