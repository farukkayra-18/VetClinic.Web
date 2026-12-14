namespace VetClinic.Web.Models.DTOs;

public record VetSummaryDto(
    int Id,
    string FullName,
    string Specialization,
    string ClinicName,
    List<string> Services);

public record VaccineItemDto(
    int Id,
    string VaccineName,
    DateOnly AdministeredDate,
    DateOnly? NextDoseDate,
    string? Notes);

public record PetVaccineTimelineDto(
    int PetId,
    string PetName,
    string Species,
    List<VaccineItemDto> PastVaccines,
    List<VaccineItemDto> UpcomingVaccines);

public record ServiceRevenueDto(
    int ServiceId,
    string ClinicName,
    string ServiceName,
    int TotalAppointments,
    int CompletedAppointments,
    decimal TotalRevenue);