using VetClinic.Web.Models.DTOs;
using VetClinic.Web.Models.Enums;

namespace VetClinic.Web.Services.Interfaces;

public interface IAppointmentService
{
    Task<ServiceResult<AppointmentDto>> CreateAppointmentAsync(string ownerUserId, CreateAppointmentDto dto);
    Task<ServiceResult<bool>> CancelByOwnerAsync(string ownerUserId, int appointmentId);
    Task<ServiceResult<bool>> UpdateStatusAsync(string actorUserId, bool isAdmin, int appointmentId, AppointmentStatus newStatus);
    Task<ServiceResult<bool>> CompleteWithNoteAsync(
        string vetUserId,
        int appointmentId,
        string examinationNote,
        string? vaccineName,
        DateOnly? nextDoseDate);
}