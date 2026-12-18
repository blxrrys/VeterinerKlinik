using System.ComponentModel;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol.Server;
using VeterinerKlinik.Data;
using VeterinerKlinik.Services;

namespace VeterinerKlinik.Mcp;

[McpServerToolType]
public class KlinikTools
{
    private readonly KlinikIslemleri _islemler;
    private readonly ApplicationDbContext _db;
    private readonly IHttpContextAccessor _http;

    public KlinikTools(KlinikIslemleri islemler, ApplicationDbContext db, IHttpContextAccessor http)
    {
        _islemler = islemler;
        _db = db;
        _http = http;
    }

    [McpServerTool(Name = "uygun_saatler"), Description("Seçilen hizmet ve tarih için boş hekim saatlerini listeler.")]
    public async Task<string> UygunSaatler(
        [Description("Hizmet numarası")] int hizmetId,
        [Description("Tarih, örneğin 2026-12-21")] string tarih)
    {
        if (!DateOnly.TryParse(tarih, out var date))
        {
            return "Tarih formatı geçersiz. Örnek: 2026-12-21";
        }

        var slots = await _islemler.GetAvailableSlotsAsync(hizmetId, date);
        return JsonSerializer.Serialize(slots);
    }

    [McpServerTool(Name = "asi_takvimi"), Description("Evcil hayvanın geçmiş ve yaklaşan aşılarını döner. Yalnızca giriş yapan kullanıcının görebileceği hayvanlar gelir.")]
    public async Task<string> AsiTakvimi([Description("Evcil hayvan adı")] string hayvanAdi)
    {
        var user = CurrentUser();
        if (user == null)
        {
            return "Giriş yapılmadı.";
        }

        var userId = user.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var vet = await _db.Veterinarians.FirstOrDefaultAsync(x => x.UserId == userId);
        var result = await _islemler.GetVaccinationCalendarAsync(
            userId,
            user.IsInRole("Admin"),
            user.IsInRole("Veteriner"),
            vet?.Id,
            hayvanAdi);

        return result == null
            ? "Bu isimde, görebileceğiniz bir evcil hayvan bulunamadı."
            : JsonSerializer.Serialize(result);
    }

    [McpServerTool(Name = "randevu_olustur"), Description("Giriş yapan üye için Bekliyor durumunda randevu oluşturur. Çakışma varsa nedenini açıklar.")]
    public async Task<string> RandevuOlustur(
        [Description("Evcil hayvan numarası")] int hayvanId,
        [Description("Hizmet numarası")] int hizmetId,
        [Description("Veteriner hekim numarası")] int hekimId,
        [Description("Başlangıç zamanı, örneğin 2026-12-21T10:00:00")] string baslangic)
    {
        var user = CurrentUser();
        if (user == null)
        {
            return "Giriş yapılmadı.";
        }

        if (!user.IsInRole("Uye") && !user.IsInRole("Admin"))
        {
            return "Randevu yalnızca hayvan sahibi oluşturabilir.";
        }

        if (!DateTime.TryParse(baslangic, out var startAt))
        {
            return "Başlangıç zamanı geçersiz. Örnek: 2026-12-21T10:00:00";
        }

        var userId = user.FindFirstValue(ClaimTypes.NameIdentifier)!;
        if (user.IsInRole("Admin") && !user.IsInRole("Uye"))
        {
            var pet = await _db.Pets.FirstOrDefaultAsync(x => x.Id == hayvanId);
            if (pet == null)
            {
                return "Evcil hayvan bulunamadı.";
            }

            userId = pet.OwnerId;
        }

        var result = await _islemler.CreateAppointmentAsync(userId, hayvanId, hizmetId, hekimId, startAt);
        return result.Message;
    }

    private ClaimsPrincipal? CurrentUser()
    {
        var user = _http.HttpContext?.User;
        return user?.Identity?.IsAuthenticated == true ? user : null;
    }
}
