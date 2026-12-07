using Microsoft.EntityFrameworkCore;
using VetClinic.Web.Data;
using VetClinic.Web.Models.DTOs;
using VetClinic.Web.Models.Enums;
using VetClinic.Web.Services.Interfaces;

namespace VetClinic.Web.Services.Implementations;

public class AvailabilityService(ApplicationDbContext db) : IAvailabilityService
{
    private const int StepMinutes = 15;

    public async Task<List<AvailableSlotDto>> GetAvailableSlotsAsync(int serviceId, DateOnly date)
    {
        var service = await db.Services.FirstOrDefaultAsync(s => s.Id == serviceId && s.IsActive);
        if (service is null) return [];

        int duration = service.DurationMinutes;
        var dayStart = date.ToDateTime(TimeOnly.MinValue);
        var dayEnd = date.AddDays(1).ToDateTime(TimeOnly.MinValue);

        var candidates = await db.Veterinarians
            .Where(v => v.VeterinarianServices.Any(vs => vs.ServiceId == serviceId))
            .Select(v => new
            {
                v.Id,
                v.FullName,
                v.Specialization,
                Windows = v.Availabilities
                    .Where(a => a.DayOfWeek == date.DayOfWeek)
                    .OrderBy(a => a.StartTime)
                    .ToList(),
                Busy = v.Appointments
                    .Where(ap =>
                        ap.StartAt >= dayStart && ap.StartAt < dayEnd &&
                        (ap.Status == AppointmentStatus.Pending || ap.Status == AppointmentStatus.Approved))
                    .Select(ap => new { ap.StartAt, ap.EndAt })
                    .ToList()
            })
            .ToListAsync();

        var results = new List<AvailableSlotDto>();
        var now = DateTime.Now;

        foreach (var vet in candidates)
        {
            foreach (var w in vet.Windows)
            {
                var cursor = date.ToDateTime(w.StartTime);
                var windowEnd = date.ToDateTime(w.EndTime);

                while (cursor.AddMinutes(duration) <= windowEnd)
                {
                    var slotEnd = cursor.AddMinutes(duration);
                    bool hasConflict = vet.Busy.Any(b => cursor < b.EndAt && b.StartAt < slotEnd);

                    if (!hasConflict && cursor > now)
                    {
                        results.Add(new AvailableSlotDto(
                            vet.Id,
                            vet.FullName,
                            vet.Specialization,
                            cursor,
                            slotEnd));
                    }

                    cursor = cursor.AddMinutes(StepMinutes);
                }
            }
        }

        return results
            .OrderBy(r => r.StartAt)
            .ThenBy(r => r.VeterinarianName)
            .ToList();
    }
}