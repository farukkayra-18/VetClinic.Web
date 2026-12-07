using VetClinic.Web.Models.Enums;

namespace VetClinic.Web.Models.DTOs;

public record AvailableSlotDto(
    int VeterinarianId,
    string VeterinarianName,
    string Specialization,
    DateTime StartAt,
    DateTime EndAt);

public record CreateAppointmentDto(
    int PetId,
    int ServiceId,
    int VeterinarianId,
    DateTime StartAt);

public record AppointmentDto(
    int Id,
    string PetName,
    string ServiceName,
    string VeterinarianName,
    DateTime StartAt,
    DateTime EndAt,
    int DurationMinutes,
    decimal Price,
    AppointmentStatus Status,
    string? ExaminationNote);

public class ServiceResult<T>
{
    public bool Succeeded { get; init; }
    public string? ErrorMessage { get; init; }
    public int StatusCode { get; init; } = 200;
    public T? Data { get; init; }

    public static ServiceResult<T> Ok(T data, int statusCode = 200) =>
        new() { Succeeded = true, Data = data, StatusCode = statusCode };

    public static ServiceResult<T> Fail(string message, int statusCode = 400) =>
        new() { Succeeded = false, ErrorMessage = message, StatusCode = statusCode };
}