using System.ComponentModel;
using System.Globalization;
using System.Security.Claims;
using System.Text;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol;
using ModelContextProtocol.Server;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Mcp;

// Yapay zekâ asistanının çağırabileceği araçlar (MCP tools).
// [McpServerToolType]: bu sınıftaki [McpServerTool] metotları araç olarak yayınlanır.
// [Description]: asistan, aracı ne zaman kullanacağına bu açıklamalara bakarak karar verir.
// Metot parametrelerindeki servisler (RandevuServisi, ApplicationDbContext...) DI'dan otomatik gelir;
// diğer parametreler (hizmetId, tarih...) asistanın gönderdiği değerlerdir.
// Araçlar, MVC sayfaları ve REST API ile AYNI servisleri kullanır.
[McpServerToolType]
public class KlinikAraclari
{
    [McpServerTool(Name = "hizmetleri_listele", ReadOnly = true)]
    [Description("Kliniğin sunduğu hizmetleri (id, ad, süre, ücret) ve her hizmeti veren hekimleri listeler. Diğer araçlar için hizmetId ve veterinerId buradan bulunur.")]
    public static async Task<string> HizmetleriListele(ApplicationDbContext db)
    {
        var hizmetler = await db.Hizmetler
            .Include(h => h.Veterinerler)
            .OrderBy(h => h.Ad)
            .ToListAsync();

        var metin = new StringBuilder();
        foreach (var h in hizmetler)
        {
            var hekimler = string.Join(", ", h.Veterinerler.Select(v => $"{v.AdSoyad} (veterinerId={v.Id})"));
            metin.AppendLine($"- hizmetId={h.Id}: {h.Ad}, {h.SureDakika} dk, {h.Ucret:0} TL. Hekimler: {hekimler}");
        }
        return metin.ToString();
    }

    [McpServerTool(Name = "uygun_saatler", ReadOnly = true)]
    [Description("Belirtilen gün, seçilen hizmet için boş olan hekimleri ve saatleri listeler.")]
    public static async Task<string> UygunSaatler(
        RandevuServisi randevuServisi,
        ApplicationDbContext db,
        [Description("Hizmetin id'si (hizmetleri_listele aracından)")] int hizmetId,
        [Description("Tarih, yyyy-MM-dd biçiminde. Örn: 2026-12-21")] string tarih)
    {
        var gun = TarihCoz(tarih);
        var hizmet = await db.Hizmetler.FindAsync(hizmetId)
            ?? throw new McpException($"hizmetId={hizmetId} olan bir hizmet yok.");

        var saatler = await randevuServisi.UygunSaatleriGetirAsync(hizmetId, gun);
        if (saatler.Count == 0)
            return $"{gun:dd.MM.yyyy} ({GunAdlari.Turkce(gun.DayOfWeek)}) günü '{hizmet.Ad}' için boş saat yok.";

        var metin = new StringBuilder($"{gun:dd.MM.yyyy} ({GunAdlari.Turkce(gun.DayOfWeek)}) - {hizmet.Ad} ({hizmet.SureDakika} dk) için boş saatler:\n");
        foreach (var grup in saatler.GroupBy(s => new { s.VeterinerId, s.VeterinerAdi }))
            metin.AppendLine($"- {grup.Key.VeterinerAdi} (veterinerId={grup.Key.VeterinerId}): " +
                             string.Join(", ", grup.Select(s => s.Baslangic.ToString("HH:mm"))));
        return metin.ToString();
    }

    [McpServerTool(Name = "asi_takvimi", ReadOnly = true)]
    [Description("Giriş yapan kullanıcının evcil hayvanının aşı geçmişini ve yaklaşan aşılarını döner.")]
    public static async Task<string> AsiTakvimi(
        AsiServisi asiServisi,
        ApplicationDbContext db,
        IHttpContextAccessor httpContextAccessor,
        [Description("Evcil hayvanın adı, örn: Pamuk")] string hayvanAdi)
    {
        var hayvan = await KullanicininHayvaniniBul(db, httpContextAccessor, hayvanAdi);
        var takvim = await asiServisi.TakvimGetirAsync(hayvan.Id);

        var metin = new StringBuilder($"{hayvan.Ad} ({hayvan.Tur}) aşı bilgileri:\n");

        metin.AppendLine("Yaklaşan aşılar:");
        if (takvim.Yaklasan.Count == 0) metin.AppendLine("- Yok");
        foreach (var a in takvim.Yaklasan)
            metin.AppendLine($"- {a.AsiAdi}: {a.SonrakiDozTarihi:dd.MM.yyyy}");

        metin.AppendLine("Geçmiş aşılar:");
        if (takvim.Gecmis.Count == 0) metin.AppendLine("- Kayıt yok");
        foreach (var a in takvim.Gecmis)
            metin.AppendLine($"- {a.AsiAdi}: {a.YapildigiTarih:dd.MM.yyyy}" +
                             (a.SonrakiDozTarihi != null ? $" (sonraki doz {a.SonrakiDozTarihi:dd.MM.yyyy})" : ""));
        return metin.ToString();
    }

    [McpServerTool(Name = "randevu_olustur", Destructive = false)]
    [Description("Giriş yapan kullanıcının evcil hayvanı için 'Bekliyor' durumunda randevu oluşturur. Saat dolu, hekim o saatte çalışmıyor veya hizmeti vermiyorsa randevu oluşturulmaz ve nedeni açıklanır.")]
    public static async Task<string> RandevuOlustur(
        RandevuServisi randevuServisi,
        ApplicationDbContext db,
        IHttpContextAccessor httpContextAccessor,
        [Description("Evcil hayvanın adı, örn: Pamuk")] string hayvanAdi,
        [Description("Hizmetin id'si (hizmetleri_listele aracından)")] int hizmetId,
        [Description("Hekimin id'si (uygun_saatler veya hizmetleri_listele aracından)")] int veterinerId,
        [Description("Randevu başlangıcı, yyyy-MM-ddTHH:mm biçiminde. Örn: 2026-12-21T10:30")] string baslangic)
    {
        var hayvan = await KullanicininHayvaniniBul(db, httpContextAccessor, hayvanAdi);

        if (!DateTime.TryParse(baslangic, CultureInfo.InvariantCulture, DateTimeStyles.None, out var zaman))
            throw new McpException("baslangic yyyy-MM-ddTHH:mm biçiminde olmalı. Örn: 2026-12-21T10:30");

        // Sayfadaki ve API'deki ile AYNI iş kuralları (mesai, çakışma...) burada da çalışır.
        var sonuc = await randevuServisi.RandevuOlusturAsync(KullaniciId(httpContextAccessor), hayvan.Id, veterinerId, hizmetId, zaman);
        if (!sonuc.Basarili)
            throw new McpException("Randevu oluşturulamadı: " + sonuc.Mesaj);

        return sonuc.Mesaj + $" (randevu no: {sonuc.Randevu!.Id})";
    }

    // ---- yardımcılar ----

    // MCP isteğini yapan kullanıcı (Bearer anahtarından Program.cs'te belirlendi)
    private static string KullaniciId(IHttpContextAccessor httpContextAccessor) =>
        httpContextAccessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? throw new McpException("Kullanıcı belirlenemedi.");

    // Yetki: sadece giriş yapan kullanıcının KENDİ hayvanları arasında arar.
    private static async Task<EvcilHayvan> KullanicininHayvaniniBul(ApplicationDbContext db, IHttpContextAccessor httpContextAccessor, string hayvanAdi)
    {
        var kullaniciId = KullaniciId(httpContextAccessor);
        var hayvanlar = await db.EvcilHayvanlar.Where(h => h.SahipId == kullaniciId).ToListAsync();

        // Büyük/küçük harf fark etmeksizin isimle eşleştir
        var hayvan = hayvanlar.FirstOrDefault(h => string.Equals(h.Ad.Trim(), hayvanAdi.Trim(), StringComparison.OrdinalIgnoreCase));
        if (hayvan == null)
        {
            var mevcut = hayvanlar.Count == 0 ? "kayıtlı hayvanınız yok" : "hayvanlarınız: " + string.Join(", ", hayvanlar.Select(h => h.Ad));
            throw new McpException($"'{hayvanAdi}' adında bir hayvanınız bulunamadı ({mevcut}).");
        }
        return hayvan;
    }

    private static DateOnly TarihCoz(string tarih)
    {
        if (!DateOnly.TryParseExact(tarih, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var gun))
            throw new McpException("tarih yyyy-MM-dd biçiminde olmalı. Örn: 2026-12-21");
        return gun;
    }
}
