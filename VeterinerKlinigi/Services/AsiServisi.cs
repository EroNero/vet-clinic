using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Services;

// Bir hayvanın aşı geçmişi ve yaklaşan aşıları.
public record AsiTakvimi(List<AsiKaydi> Gecmis, List<AsiKaydi> Yaklasan);

// İş kuralları servis katmanında: MVC sayfası, REST API ve MCP aracı
// aynı metodu çağırır, böylece kural tek yerde yazılmış olur.
public class AsiServisi(ApplicationDbContext db)
{
    public async Task<AsiTakvimi> TakvimGetirAsync(int evcilHayvanId)
    {
        var bugun = DateOnly.FromDateTime(DateTime.Today);

        // LINQ: hayvanın tüm aşıları, yapılış tarihine göre yeniden eskiye
        var gecmis = await db.AsiKayitlari
            .Where(a => a.EvcilHayvanId == evcilHayvanId)
            .OrderByDescending(a => a.YapildigiTarih)
            .ToListAsync();

        // LINQ: sonraki dozu bugün veya sonrasında olanlar, en yakın tarih önce
        var yaklasan = await db.AsiKayitlari
            .Where(a => a.EvcilHayvanId == evcilHayvanId
                     && a.SonrakiDozTarihi != null
                     && a.SonrakiDozTarihi >= bugun)
            .OrderBy(a => a.SonrakiDozTarihi)
            .ToListAsync();

        return new AsiTakvimi(gecmis, yaklasan);
    }
}
