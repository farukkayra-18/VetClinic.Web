using Microsoft.EntityFrameworkCore;
using VetClinic.Web.Data;
using VetClinic.Web.Models.DTOs;
using VetClinic.Web.Models.Entities;
using VetClinic.Web.Models.Enums;
using VetClinic.Web.Services.Interfaces;

namespace VetClinic.Web.Services.Implementations;

public class AppointmentService(ApplicationDbContext db) : IAppointmentService
{
    public async Task<ServiceResult<AppointmentDto>> CreateAppointmentAsync(string ownerUserId, CreateAppointmentDto dto)
    {
        if (dto.StartAt <= DateTime.Now)
            return ServiceResult<AppointmentDto>.Fail("Geçmiş bir tarih ve saat için randevu alınamaz.", 400);

        // 1. IDOR kontrolü: Hayvan gerçekten bu kullanıcıya mı ait?
        var pet = await db.Pets.FirstOrDefaultAsync(p => p.Id == dto.PetId && p.OwnerId == ownerUserId);
        if (pet is null)
            return ServiceResult<AppointmentDto>.Fail("Seçilen evcil hayvan bulunamadı veya size ait değil.", 403);

        // 2. Hizmet aktif mi?
        var service = await db.Services.FirstOrDefaultAsync(s => s.Id == dto.ServiceId && s.IsActive);
        if (service is null)
            return ServiceResult<AppointmentDto>.Fail("Seçilen hizmet bulunamadı veya aktif değil.", 404);

        // 3. Hekim bu hizmeti verebiliyor mu?
        var vet = await db.Veterinarians
            .Include(v => v.VeterinarianServices)
            .Include(v => v.Availabilities)
            .FirstOrDefaultAsync(v => v.Id == dto.VeterinarianId);

        if (vet is null)
            return ServiceResult<AppointmentDto>.Fail("Seçilen veteriner hekim bulunamadı.", 404);

        if (!vet.VeterinarianServices.Any(vs => vs.ServiceId == service.Id))
            return ServiceResult<AppointmentDto>.Fail($"{vet.FullName} bu hizmeti vermemektedir.", 400);

        // 4. Hizmet süresi dahil hekimin çalışma aralığında mı?
        var endAt = dto.StartAt.AddMinutes(service.DurationMinutes);
        var startTime = TimeOnly.FromDateTime(dto.StartAt);
        var endTime = TimeOnly.FromDateTime(endAt);

        bool inWindow = vet.Availabilities.Any(a =>
            a.DayOfWeek == dto.StartAt.DayOfWeek &&
            a.StartTime <= startTime &&
            a.EndTime >= endTime);

        if (!inWindow)
            return ServiceResult<AppointmentDto>.Fail("Seçilen saat aralığı hekimin müsaitlik saatleri dışındadır.", 409);

        // 5. Süre bazlı çakışma kontrolü (Pending ve Approved randevular)
        bool hasConflict = await db.Appointments.AnyAsync(ap =>
            ap.VeterinarianId == vet.Id &&
            (ap.Status == AppointmentStatus.Pending || ap.Status == AppointmentStatus.Approved) &&
            dto.StartAt < ap.EndAt && ap.StartAt < endAt);

        if (hasConflict)
            return ServiceResult<AppointmentDto>.Fail(
                $"{vet.FullName} için {dto.StartAt:HH:mm}–{endAt:HH:mm} aralığında başka bir randevu ile çakışma var.", 409);

        // 6. Randevuyu Bekliyor durumunda ve ücret/süre snapshot'ı ile kaydet
        var appointment = new Appointment
        {
            PetId = pet.Id,
            VeterinarianId = vet.Id,
            ServiceId = service.Id,
            StartAt = dto.StartAt,
            EndAt = endAt,
            DurationMinutesSnapshot = service.DurationMinutes,
            PriceSnapshot = service.Price,
            Status = AppointmentStatus.Pending
        };

        db.Appointments.Add(appointment);
        await db.SaveChangesAsync();

        var resultDto = new AppointmentDto(
            appointment.Id,
            pet.Name,
            service.Name,
            vet.FullName,
            appointment.StartAt,
            appointment.EndAt,
            appointment.DurationMinutesSnapshot,
            appointment.PriceSnapshot,
            appointment.Status,
            appointment.ExaminationNote);

        return ServiceResult<AppointmentDto>.Ok(resultDto, 201);
    }

    public async Task<ServiceResult<bool>> CancelByOwnerAsync(string ownerUserId, int appointmentId)
    {
        var ap = await db.Appointments
            .Include(a => a.Pet)
            .FirstOrDefaultAsync(a => a.Id == appointmentId);

        if (ap is null) return ServiceResult<bool>.Fail("Randevu bulunamadı.", 404);
        if (ap.Pet.OwnerId != ownerUserId) return ServiceResult<bool>.Fail("Bu randevuya erişim yetkiniz yok.", 403);
        if (ap.Status is AppointmentStatus.Completed or AppointmentStatus.Cancelled)
            return ServiceResult<bool>.Fail("Bu randevu iptal edilemez.", 400);

        ap.Status = AppointmentStatus.Cancelled;
        await db.SaveChangesAsync();
        return ServiceResult<bool>.Ok(true);
    }

    public async Task<ServiceResult<bool>> UpdateStatusAsync(
        string actorUserId, bool isAdmin, int appointmentId, AppointmentStatus newStatus)
    {
        if (newStatus is not (AppointmentStatus.Approved or AppointmentStatus.Rejected))
            return ServiceResult<bool>.Fail("Geçersiz durum geçişi.", 400);

        var ap = await db.Appointments
            .Include(a => a.Veterinarian)
            .FirstOrDefaultAsync(a => a.Id == appointmentId);

        if (ap is null) return ServiceResult<bool>.Fail("Randevu bulunamadı.", 404);
        if (!isAdmin && ap.Veterinarian.UserId != actorUserId)
            return ServiceResult<bool>.Fail("Bu randevuyu yalnızca ilgili veteriner veya Admin yönetebilir.", 403);
        if (ap.Status != AppointmentStatus.Pending)
            return ServiceResult<bool>.Fail("Yalnızca 'Bekliyor' durumundaki randevular onaylanabilir veya reddedilebilir.", 400);

        ap.Status = newStatus;
        await db.SaveChangesAsync();
        return ServiceResult<bool>.Ok(true);
    }

    public async Task<ServiceResult<bool>> CompleteWithNoteAsync(
        string vetUserId,
        int appointmentId,
        string examinationNote,
        string? vaccineName,
        DateOnly? nextDoseDate)
    {
        var ap = await db.Appointments
            .Include(a => a.Veterinarian)
            .FirstOrDefaultAsync(a => a.Id == appointmentId);

        if (ap is null) return ServiceResult<bool>.Fail("Randevu bulunamadı.", 404);
        if (ap.Veterinarian.UserId != vetUserId)
            return ServiceResult<bool>.Fail("Muayene notunu yalnızca randevunun atandığı veteriner girebilir.", 403);
        if (ap.Status != AppointmentStatus.Approved)
            return ServiceResult<bool>.Fail("Yalnızca onaylanmış randevular tamamlanabilir.", 400);
        if (ap.StartAt.Date > DateTime.Today)
            return ServiceResult<bool>.Fail("Randevu günü gelmeden muayene notu girilemez.", 400);

        var adminDate = DateOnly.FromDateTime(ap.StartAt);
        if (!string.IsNullOrWhiteSpace(vaccineName) && nextDoseDate.HasValue && nextDoseDate.Value <= adminDate)
            return ServiceResult<bool>.Fail("Bir sonraki aşı dozu tarihi muayene tarihinden sonra olmalıdır.", 400);

        ap.ExaminationNote = examinationNote.Trim();
        ap.Status = AppointmentStatus.Completed;

        // Muayenede aşı yapıldıysa aynı işlemde VaccinationRecord da oluştur
        if (!string.IsNullOrWhiteSpace(vaccineName))
        {
            db.VaccinationRecords.Add(new VaccinationRecord
            {
                PetId = ap.PetId,
                VaccineName = vaccineName.Trim(),
                AdministeredDate = adminDate,
                NextDoseDate = nextDoseDate,
                Notes = $"Muayene #{ap.Id}: {ap.ExaminationNote}"
            });
        }

        await db.SaveChangesAsync();
        return ServiceResult<bool>.Ok(true);
    }
}