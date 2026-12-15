using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Controllers;

[Authorize]
public class RandevuController(ApplicationDbContext db, RandevuServisi randevuServisi) : Controller
{
    private string KullaniciId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    // Rolüne göre görebileceği randevular:
    // Admin: hepsi, Veteriner: kendisine ait olanlar, Üye: kendi hayvanlarının randevuları
    private IQueryable<Randevu> ErisilebilirRandevular()
    {
        IQueryable<Randevu> sorgu = db.Randevular
            .Include(r => r.EvcilHayvan).ThenInclude(h => h!.Sahip)
            .Include(r => r.Veteriner)
            .Include(r => r.Hizmet);

        if (User.IsInRole(Roller.Admin))
            return sorgu;
        if (User.IsInRole(Roller.Veteriner))
            return sorgu.Where(r => r.Veteriner!.KullaniciId == KullaniciId);
        return sorgu.Where(r => r.EvcilHayvan!.SahipId == KullaniciId);
    }

    public async Task<IActionResult> Index()
    {
        var randevular = await ErisilebilirRandevular()
            .OrderByDescending(r => r.Baslangic)
            .ToListAsync();
        return View(randevular);
    }

    // Randevu al: hayvan, hizmet ve tarih seçilince uygun saatler listelenir
    [Authorize(Roles = Roller.Uye)]
    public async Task<IActionResult> Al(int? evcilHayvanId, int? hizmetId, DateOnly? tarih)
    {
        var model = new RandevuAlViewModel
        {
            EvcilHayvanId = evcilHayvanId,
            HizmetId = hizmetId,
            Tarih = tarih ?? DateOnly.FromDateTime(DateTime.Today.AddDays(1)),
            Hayvanlar = await db.EvcilHayvanlar.Where(h => h.SahipId == KullaniciId).OrderBy(h => h.Ad).ToListAsync(),
            Hizmetler = await db.Hizmetler.OrderBy(h => h.Ad).ToListAsync()
        };

        if (evcilHayvanId != null && hizmetId != null && tarih != null)
            model.UygunSaatler = await randevuServisi.UygunSaatleriGetirAsync(hizmetId.Value, tarih.Value);

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roller.Uye)]
    public async Task<IActionResult> Al(int evcilHayvanId, int veterinerId, int hizmetId, DateTime baslangic)
    {
        // Tüm kontroller (sahiplik, mesai, çakışma) serviste yapılır.
        var sonuc = await randevuServisi.RandevuOlusturAsync(KullaniciId, evcilHayvanId, veterinerId, hizmetId, baslangic);
        if (!sonuc.Basarili)
        {
            TempData["Hata"] = sonuc.Mesaj;
            return RedirectToAction(nameof(Al), new { evcilHayvanId, hizmetId, tarih = DateOnly.FromDateTime(baslangic).ToString("yyyy-MM-dd") });
        }

        TempData["Mesaj"] = sonuc.Mesaj;
        return RedirectToAction(nameof(Index));
    }

    // Veteriner (kendi randevusu) veya Admin, bekleyen randevuyu onaylar.
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roller.Veteriner + "," + Roller.Admin)]
    public Task<IActionResult> Onayla(int id) => DurumDegistir(id, RandevuDurumu.Onaylandi, "Randevu onaylandı.");

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roller.Veteriner + "," + Roller.Admin)]
    public Task<IActionResult> Reddet(int id) => DurumDegistir(id, RandevuDurumu.Reddedildi, "Randevu reddedildi.");

    // Sadece "Bekliyor" durumundaki randevu onaylanabilir/reddedilebilir.
    private async Task<IActionResult> DurumDegistir(int id, RandevuDurumu yeniDurum, string mesaj)
    {
        var randevu = await ErisilebilirRandevular().FirstOrDefaultAsync(r => r.Id == id);
        if (randevu == null)
            return NotFound();
        if (randevu.Durum != RandevuDurumu.Bekliyor)
        {
            TempData["Hata"] = "Sadece onay bekleyen randevuların durumu değiştirilebilir.";
            return RedirectToAction(nameof(Index));
        }

        randevu.Durum = yeniDurum;
        await db.SaveChangesAsync();
        TempData["Mesaj"] = mesaj;
        return RedirectToAction(nameof(Index));
    }

    // Hekim, onaylanmış randevu için muayene notu girer; randevu "Tamamlandı" olur.
    // Tamamlanmış randevunun notu da sonradan düzenlenebilir.
    [Authorize(Roles = Roller.Veteriner)]
    public async Task<IActionResult> MuayeneNotu(int id)
    {
        var randevu = await ErisilebilirRandevular().FirstOrDefaultAsync(r => r.Id == id);
        if (randevu == null)
            return NotFound();
        if (randevu.Durum != RandevuDurumu.Onaylandi && randevu.Durum != RandevuDurumu.Tamamlandi)
        {
            TempData["Hata"] = "Muayene notu sadece onaylanmış randevulara girilebilir.";
            return RedirectToAction(nameof(Index));
        }

        return View(new MuayeneNotuViewModel
        {
            RandevuId = randevu.Id,
            MuayeneNotu = randevu.MuayeneNotu ?? "",
            HayvanAdi = randevu.EvcilHayvan?.Ad,
            HizmetAdi = randevu.Hizmet?.Ad,
            Baslangic = randevu.Baslangic
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roller.Veteriner)]
    public async Task<IActionResult> MuayeneNotu(MuayeneNotuViewModel model)
    {
        var randevu = await ErisilebilirRandevular().FirstOrDefaultAsync(r => r.Id == model.RandevuId);
        if (randevu == null)
            return NotFound();
        if (randevu.Durum != RandevuDurumu.Onaylandi && randevu.Durum != RandevuDurumu.Tamamlandi)
            return BadRequest();

        if (!ModelState.IsValid)
        {
            model.HayvanAdi = randevu.EvcilHayvan?.Ad;
            model.HizmetAdi = randevu.Hizmet?.Ad;
            model.Baslangic = randevu.Baslangic;
            return View(model);
        }

        randevu.MuayeneNotu = model.MuayeneNotu;
        randevu.Durum = RandevuDurumu.Tamamlandi;
        await db.SaveChangesAsync();
        TempData["Mesaj"] = "Muayene notu kaydedildi, randevu tamamlandı.";
        return RedirectToAction(nameof(Index));
    }

    // Admin herhangi bir randevuyu silebilir.
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roller.Admin)]
    public async Task<IActionResult> Sil(int id)
    {
        var randevu = await db.Randevular.FindAsync(id);
        if (randevu == null)
            return NotFound();

        db.Randevular.Remove(randevu);
        await db.SaveChangesAsync();
        TempData["Mesaj"] = "Randevu silindi.";
        return RedirectToAction(nameof(Index));
    }

    // Üye, henüz onaylanmamış randevusunu iptal edebilir (kayıt silinir).
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roller.Uye)]
    public async Task<IActionResult> Iptal(int id)
    {
        var randevu = await ErisilebilirRandevular().FirstOrDefaultAsync(r => r.Id == id);
        if (randevu == null)
            return NotFound();
        if (randevu.Durum != RandevuDurumu.Bekliyor)
        {
            TempData["Hata"] = "Sadece onay bekleyen randevular iptal edilebilir.";
            return RedirectToAction(nameof(Index));
        }

        db.Randevular.Remove(randevu);
        await db.SaveChangesAsync();
        TempData["Mesaj"] = "Randevu iptal edildi.";
        return RedirectToAction(nameof(Index));
    }
}
