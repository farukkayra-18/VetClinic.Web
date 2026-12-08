using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetClinic.Web.Data;
using VetClinic.Web.Models.DTOs;
using VetClinic.Web.Services.Interfaces;

namespace VetClinic.Web.Controllers.Api;

[ApiController]
[Route("api")]
public class ClinicApiController(
    ApplicationDbContext db,
    IReportService reportService,
    IAvailabilityService availabilityService,
    IVaccinationService vaccinationService,
    IAppointmentService appointmentService) : ControllerBase
{
    // 1. Tüm veterinerleri listeleme (uzmanlık veya hizmete göre LINQ filtreli)
    [HttpGet("veterinarians")]
    public async Task<ActionResult<List<VetSummaryDto>>> GetVeterinarians(
        [FromQuery] string? specialization,
        [FromQuery] int? serviceId)
    {
        var result = await reportService.GetVeterinariansAsync(specialization, serviceId);
        return Ok(result);
    }

    // 2. Belirli tarihte, seçilen hizmet için uygun hekim ve saatler
    [HttpGet("availability")]
    public async Task<ActionResult<List<AvailableSlotDto>>> GetAvailability(
        [FromQuery] int serviceId,
        [FromQuery] DateOnly date)
    {
        if (serviceId <= 0 || date == default)
            return BadRequest(new { error = "Geçerli bir serviceId ve date (yyyy-MM-dd) parametresi gönderiniz." });

        bool serviceExists = await db.Services.AnyAsync(s => s.Id == serviceId && s.IsActive);
        if (!serviceExists)
            return NotFound(new { error = "Seçilen hizmet bulunamadı." });

        var slots = await availabilityService.GetAvailableSlotsAsync(serviceId, date);
        return Ok(slots);
    }

    // 3. Bir evcil hayvanın aşı geçmişi ve yaklaşan aşıları (IDOR korumalı)
    [Authorize]
    [HttpGet("pets/{id:int}/vaccines")]
    public async Task<ActionResult<PetVaccineTimelineDto>> GetPetVaccines(int id)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        bool isAdminOrVet = User.IsInRole(SeedData.RoleAdmin) || User.IsInRole(SeedData.RoleVet);

        var res = await vaccinationService.GetPetVaccinesByIdAsync(id, userId, isAdminOrVet);
        if (!res.Succeeded)
            return StatusCode(res.StatusCode, new { error = res.ErrorMessage });

        return Ok(res.Data);
    }

    // 4. Hizmet türüne göre randevu sayısı ve ciro raporu (Yalnızca Admin)
    [Authorize(Roles = SeedData.RoleAdmin)]
    [HttpGet("reports/revenue-by-service")]
    public async Task<ActionResult<List<ServiceRevenueDto>>> GetRevenueByService(
        [FromQuery] DateOnly? from,
        [FromQuery] DateOnly? to)
    {
        if (from.HasValue && to.HasValue && to.Value < from.Value)
            return BadRequest(new { error = "Bitiş tarihi başlangıç tarihinden önce olamaz." });

        var report = await reportService.GetRevenueByServiceAsync(from, to);
        return Ok(report);
    }

    // 5. REST API üzerinden randevu oluşturma (201 Created / 409 Conflict)
    [Authorize(Roles = SeedData.RoleMember)]
    [HttpPost("appointments")]
    public async Task<ActionResult<AppointmentDto>> CreateAppointment([FromBody] CreateAppointmentDto dto)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var res = await appointmentService.CreateAppointmentAsync(userId, dto);

        if (!res.Succeeded)
            return StatusCode(res.StatusCode, new { error = res.ErrorMessage });

        return StatusCode(StatusCodes.Status201Created, res.Data);
    }
}