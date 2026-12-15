using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Controllers;

// Evcil hayvan CRUD.
// Üye sadece KENDİ hayvanlarını görür/değiştirir; Admin hepsini görür.
[Authorize(Roles = Roller.Uye + "," + Roller.Admin)]
public class EvcilHayvanController(ApplicationDbContext db, AsiServisi asiServisi) : Controller
{
    // Giriş yapan kullanıcının Id'si (cookie'den gelir, kullanıcı değiştiremez)
    private string KullaniciId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    // YETKİ KONTROLÜNÜN KALBİ:
    // Tüm sorgular bu metotla başlar. Üye ise sadece kendi hayvanları gelir.
    // Böylece adres çubuğuna başkasının hayvan id'si yazılırsa kayıt bulunamaz (404).
    private IQueryable<EvcilHayvan> ErisilebilirHayvanlar()
    {
        if (User.IsInRole(Roller.Admin))
            return db.EvcilHayvanlar;
        return db.EvcilHayvanlar.Where(h => h.SahipId == KullaniciId);
    }

    public async Task<IActionResult> Index()
    {
        var hayvanlar = await ErisilebilirHayvanlar()
            .Include(h => h.Sahip)
            .OrderBy(h => h.Ad)
            .ToListAsync();
        return View(hayvanlar);
    }

    public async Task<IActionResult> Detay(int id)
    {
        var hayvan = await ErisilebilirHayvanlar()
            .Include(h => h.Sahip)
            .FirstOrDefaultAsync(h => h.Id == id);
        if (hayvan == null)
            return NotFound();

        ViewBag.AsiTakvimi = await asiServisi.TakvimGetirAsync(id);

        // Muayene geçmişi: tamamlanmış randevular ve hekim notları
        ViewBag.MuayeneGecmisi = await db.Randevular
            .Include(r => r.Veteriner)
            .Include(r => r.Hizmet)
            .Where(r => r.EvcilHayvanId == id && r.Durum == RandevuDurumu.Tamamlandi)
            .OrderByDescending(r => r.Baslangic)
            .ToListAsync();
        return View(hayvan);
    }

    // Hayvanı sadece üyeler ekler (sahibi kendisi olur).
    [Authorize(Roles = Roller.Uye)]
    public IActionResult Ekle()
    {
        return View(new EvcilHayvan { DogumTarihi = DateOnly.FromDateTime(DateTime.Today) });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roller.Uye)]
    public async Task<IActionResult> Ekle([Bind("Ad,Tur,Irk,DogumTarihi,Kilo")] EvcilHayvan hayvan)
    {
        DogumTarihiniKontrolEt(hayvan);
        if (!ModelState.IsValid)
            return View(hayvan);

        // Sahip formdan DEĞİL, giriş yapan kullanıcıdan alınır.
        hayvan.SahipId = KullaniciId;
        db.EvcilHayvanlar.Add(hayvan);
        await db.SaveChangesAsync();
        TempData["Mesaj"] = $"{hayvan.Ad} eklendi.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Duzenle(int id)
    {
        var hayvan = await ErisilebilirHayvanlar().FirstOrDefaultAsync(h => h.Id == id);
        if (hayvan == null)
            return NotFound();
        return View(hayvan);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, [Bind("Id,Ad,Tur,Irk,DogumTarihi,Kilo")] EvcilHayvan form)
    {
        if (id != form.Id)
            return BadRequest();

        var hayvan = await ErisilebilirHayvanlar().FirstOrDefaultAsync(h => h.Id == id);
        if (hayvan == null)
            return NotFound();

        DogumTarihiniKontrolEt(form);
        if (!ModelState.IsValid)
            return View(form);

        hayvan.Ad = form.Ad;
        hayvan.Tur = form.Tur;
        hayvan.Irk = form.Irk;
        hayvan.DogumTarihi = form.DogumTarihi;
        hayvan.Kilo = form.Kilo;
        await db.SaveChangesAsync();
        TempData["Mesaj"] = $"{hayvan.Ad} güncellendi.";
        return RedirectToAction(nameof(Detay), new { id });
    }

    public async Task<IActionResult> Sil(int id)
    {
        var hayvan = await ErisilebilirHayvanlar().FirstOrDefaultAsync(h => h.Id == id);
        if (hayvan == null)
            return NotFound();
        return View(hayvan);
    }

    [HttpPost, ActionName("Sil")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SilOnay(int id)
    {
        var hayvan = await ErisilebilirHayvanlar().FirstOrDefaultAsync(h => h.Id == id);
        if (hayvan == null)
            return NotFound();

        // Aşı kayıtları ve randevular da birlikte silinir (cascade).
        db.EvcilHayvanlar.Remove(hayvan);
        await db.SaveChangesAsync();
        TempData["Mesaj"] = $"{hayvan.Ad} silindi.";
        return RedirectToAction(nameof(Index));
    }

    // ---------------- AŞI KAYITLARI ----------------

    // Aşı kaydına erişim de hayvana erişime bağlı: başkasının hayvanının aşısı bulunamaz.
    private Task<AsiKaydi?> ErisilebilirAsiKaydiAsync(int id)
    {
        return db.AsiKayitlari
            .Include(a => a.EvcilHayvan)
            .FirstOrDefaultAsync(a => a.Id == id
                                   && ErisilebilirHayvanlar().Any(h => h.Id == a.EvcilHayvanId));
    }

    public async Task<IActionResult> AsiEkle(int evcilHayvanId)
    {
        var hayvan = await ErisilebilirHayvanlar().FirstOrDefaultAsync(h => h.Id == evcilHayvanId);
        if (hayvan == null)
            return NotFound();

        ViewBag.HayvanAdi = hayvan.Ad;
        return View("AsiForm", new AsiKaydi
        {
            EvcilHayvanId = evcilHayvanId,
            YapildigiTarih = DateOnly.FromDateTime(DateTime.Today)
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AsiEkle([Bind("EvcilHayvanId,AsiAdi,YapildigiTarih,SonrakiDozTarihi")] AsiKaydi asi)
    {
        var hayvan = await ErisilebilirHayvanlar().FirstOrDefaultAsync(h => h.Id == asi.EvcilHayvanId);
        if (hayvan == null)
            return NotFound();

        AsiTarihleriniKontrolEt(asi);
        if (!ModelState.IsValid)
        {
            ViewBag.HayvanAdi = hayvan.Ad;
            return View("AsiForm", asi);
        }

        db.AsiKayitlari.Add(asi);
        await db.SaveChangesAsync();
        TempData["Mesaj"] = "Aşı kaydı eklendi.";
        return RedirectToAction(nameof(Detay), new { id = asi.EvcilHayvanId });
    }

    public async Task<IActionResult> AsiDuzenle(int id)
    {
        var asi = await ErisilebilirAsiKaydiAsync(id);
        if (asi == null)
            return NotFound();

        ViewBag.HayvanAdi = asi.EvcilHayvan!.Ad;
        return View("AsiForm", asi);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AsiDuzenle(int id, [Bind("Id,AsiAdi,YapildigiTarih,SonrakiDozTarihi")] AsiKaydi form)
    {
        var asi = await ErisilebilirAsiKaydiAsync(id);
        if (asi == null || id != form.Id)
            return NotFound();

        form.EvcilHayvanId = asi.EvcilHayvanId;
        AsiTarihleriniKontrolEt(form);
        if (!ModelState.IsValid)
        {
            ViewBag.HayvanAdi = asi.EvcilHayvan!.Ad;
            return View("AsiForm", form);
        }

        asi.AsiAdi = form.AsiAdi;
        asi.YapildigiTarih = form.YapildigiTarih;
        asi.SonrakiDozTarihi = form.SonrakiDozTarihi;
        await db.SaveChangesAsync();
        TempData["Mesaj"] = "Aşı kaydı güncellendi.";
        return RedirectToAction(nameof(Detay), new { id = asi.EvcilHayvanId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AsiSil(int id)
    {
        var asi = await ErisilebilirAsiKaydiAsync(id);
        if (asi == null)
            return NotFound();

        db.AsiKayitlari.Remove(asi);
        await db.SaveChangesAsync();
        TempData["Mesaj"] = "Aşı kaydı silindi.";
        return RedirectToAction(nameof(Detay), new { id = asi.EvcilHayvanId });
    }

    private void AsiTarihleriniKontrolEt(AsiKaydi asi)
    {
        if (asi.YapildigiTarih > DateOnly.FromDateTime(DateTime.Today))
            ModelState.AddModelError(nameof(AsiKaydi.YapildigiTarih), "Yapıldığı tarih gelecekte olamaz.");
        if (asi.SonrakiDozTarihi != null && asi.SonrakiDozTarihi <= asi.YapildigiTarih)
            ModelState.AddModelError(nameof(AsiKaydi.SonrakiDozTarihi), "Sonraki doz tarihi, yapıldığı tarihten sonra olmalıdır.");
    }

    private void DogumTarihiniKontrolEt(EvcilHayvan hayvan)
    {
        if (hayvan.DogumTarihi > DateOnly.FromDateTime(DateTime.Today))
            ModelState.AddModelError(nameof(EvcilHayvan.DogumTarihi), "Doğum tarihi gelecekte olamaz.");
    }
}
