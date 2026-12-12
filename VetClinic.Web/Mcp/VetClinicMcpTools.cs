using System.ComponentModel;
using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol.Server;
using VetClinic.Web.Data;
using VetClinic.Web.Models.DTOs;
using VetClinic.Web.Services.Interfaces;

namespace VetClinic.Web.Mcp;

[McpServerToolType]
public class VetClinicMcpTools(
    ApplicationDbContext db,
    IAvailabilityService availabilityService,
    IVaccinationService vaccinationService,
    IAppointmentService appointmentService,
    IHttpContextAccessor httpContextAccessor)
{
    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    private string CurrentUserId =>
        httpContextAccessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? throw new UnauthorizedAccessException("Kimliği doğrulanmış kullanıcı bulunamadı.");

    [McpServerTool(Name = "uygun_saatler")]
    [Description("Belirli bir hizmet ve tarih (yyyy-MM-dd) için uygun veteriner hekimleri ve boş randevu saatlerini listeler.")]
    public async Task<string> UygunSaatler(
        [Description("Hizmet ID değeri (ör. 1)")] int hizmetId,
        [Description("Tarih (yyyy-MM-dd formatında, ör. 2026-12-15)")] string tarih)
    {
        if (!DateOnly.TryParse(tarih, out var parsedDate))
            return JsonSerializer.Serialize(new { basarili = false, mesaj = "Tarih formatı yyyy-MM-dd olmalıdır." }, JsonOpts);

        var slots = await availabilityService.GetAvailableSlotsAsync(hizmetId, parsedDate);
        if (slots.Count == 0)
            return JsonSerializer.Serialize(new { basarili = true, mesaj = "Bu tarih ve hizmet için uygun saat bulunamadı.", saatler = slots }, JsonOpts);

        return JsonSerializer.Serialize(new
        {
            basarili = true,
            tarih = parsedDate.ToString("yyyy-MM-dd"),
            toplamUygunSaat = slots.Count,
            saatler = slots.Select(s => new
            {
                hekimId = s.VeterinarianId,
                hekimAdi = s.VeterinarianName,
                uzmanlik = s.Specialization,
                baslangic = s.StartAt.ToString("yyyy-MM-dd HH:mm"),
                bitis = s.EndAt.ToString("HH:mm")
            })
        }, JsonOpts);
    }

    [McpServerTool(Name = "asi_takvimi")]
    [Description("Giriş yapmış hayvan sahibinin belirtilen evcil hayvanına ait geçmiş ve yaklaşan aşı kayıtlarını döndürür.")]
    public async Task<string> AsiTakvimi(
        [Description("Evcil hayvanın adı (ör. Maya, Pamuk)")] string hayvanAdi)
    {
        var result = await vaccinationService.GetPetVaccinesByNameForOwnerAsync(CurrentUserId, hayvanAdi);
        if (!result.Succeeded)
            return JsonSerializer.Serialize(new { basarili = false, mesaj = result.ErrorMessage }, JsonOpts);

        return JsonSerializer.Serialize(new { basarili = true, veri = result.Data }, JsonOpts);
    }

    [McpServerTool(Name = "randevu_olustur")]
    [Description("Giriş yapmış hayvan sahibinin evcil hayvanı için 'Bekliyor' durumunda yeni randevu oluşturur; çakışma veya kural ihlali varsa nedenini açıklar.")]
    public async Task<string> RandevuOlustur(
        [Description("Evcil hayvanın adı (ör. Maya)")] string hayvanAdi,
        [Description("Hizmet ID değeri")] int hizmetId,
        [Description("Veteriner hekim ID değeri")] int hekimId,
        [Description("Randevu tarih ve saati (yyyy-MM-dd HH:mm, ör. 2026-12-15 10:00)")] string tarihSaat)
    {
        if (!DateTime.TryParse(tarihSaat, out var startAt))
            return JsonSerializer.Serialize(new { basarili = false, mesaj = "Tarih/saat formatı 'yyyy-MM-dd HH:mm' olmalıdır." }, JsonOpts);

        var normalized = hayvanAdi.Trim().ToLower();
        var pet = await db.Pets.FirstOrDefaultAsync(p => p.OwnerId == CurrentUserId && p.Name.ToLower() == normalized);
        if (pet is null)
            return JsonSerializer.Serialize(new { basarili = false, mesaj = $"Hesabınızda '{hayvanAdi}' adında bir evcil hayvan bulunamadı." }, JsonOpts);

        var res = await appointmentService.CreateAppointmentAsync(
            CurrentUserId,
            new CreateAppointmentDto(pet.Id, hizmetId, hekimId, startAt));

        if (!res.Succeeded)
            return JsonSerializer.Serialize(new { basarili = false, mesaj = res.ErrorMessage }, JsonOpts);

        return JsonSerializer.Serialize(new
        {
            basarili = true,
            mesaj = "Randevu 'Bekliyor' durumunda oluşturuldu.",
            randevu = res.Data
        }, JsonOpts);
    }
}