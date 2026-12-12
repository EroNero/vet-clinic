using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Controllers;

// Veteriner hekim CRUD. Sadece Admin.
[Authorize(Roles = Roller.Admin)]
public class VeterinerController(ApplicationDbContext db, UserManager<Kullanici> userManager) : Controller
{
    public async Task<IActionResult> Index()
    {
        // Include: ilişkili tabloyu (hizmetler) da birlikte getir.
        var veterinerler = await db.Veterinerler
            .Include(v => v.Hizmetler)
            .OrderBy(v => v.AdSoyad)
            .ToListAsync();
        return View(veterinerler);
    }

    // Hekimin detayı: hizmetleri ve haftalık çalışma saatleri
    public async Task<IActionResult> Detay(int id)
    {
        var veteriner = await db.Veterinerler
            .Include(v => v.Hizmetler)
            .Include(v => v.Musaitlikler)
            .Include(v => v.Kullanici)
            .FirstOrDefaultAsync(v => v.Id == id);
        if (veteriner == null)
            return NotFound();
        return View(veteriner);
    }

    // Hekim için giriş hesabı açar (Veteriner rolüyle), böylece hekim
    // kendi randevularını görüp onaylayabilir.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> HesapOlustur(int id, string email, string sifre)
    {
        var veteriner = await db.Veterinerler.FindAsync(id);
        if (veteriner == null)
            return NotFound();

        if (veteriner.KullaniciId != null)
        {
            TempData["Hata"] = "Bu hekimin zaten bir hesabı var.";
            return RedirectToAction(nameof(Detay), new { id });
        }
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(sifre))
        {
            TempData["Hata"] = "E-posta ve şifre zorunludur.";
            return RedirectToAction(nameof(Detay), new { id });
        }

        var kullanici = new Kullanici { UserName = email, Email = email, AdSoyad = veteriner.AdSoyad };
        var sonuc = await userManager.CreateAsync(kullanici, sifre);
        if (!sonuc.Succeeded)
        {
            TempData["Hata"] = string.Join(" ", sonuc.Errors.Select(e => e.Description));
            return RedirectToAction(nameof(Detay), new { id });
        }

        await userManager.AddToRoleAsync(kullanici, Roller.Veteriner);
        veteriner.KullaniciId = kullanici.Id;
        await db.SaveChangesAsync();

        TempData["Mesaj"] = "Hekim için giriş hesabı oluşturuldu.";
        return RedirectToAction(nameof(Detay), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MusaitlikEkle([Bind("VeterinerId,Gun,BaslangicSaati,BitisSaati")] Musaitlik musaitlik)
    {
        // Sunucu tarafı kontrol: bitiş saati başlangıçtan sonra olmalı
        if (musaitlik.BitisSaati <= musaitlik.BaslangicSaati)
            TempData["Hata"] = "Bitiş saati başlangıç saatinden sonra olmalıdır.";
        // Aynı gün için çakışan bir saat aralığı var mı?
        else if (await db.Musaitlikler.AnyAsync(m => m.VeterinerId == musaitlik.VeterinerId
                                                  && m.Gun == musaitlik.Gun
                                                  && m.BaslangicSaati < musaitlik.BitisSaati
                                                  && musaitlik.BaslangicSaati < m.BitisSaati))
            TempData["Hata"] = "Bu gün için çakışan bir çalışma saati zaten var.";
        else
        {
            db.Musaitlikler.Add(musaitlik);
            await db.SaveChangesAsync();
            TempData["Mesaj"] = "Çalışma saati eklendi.";
        }
        return RedirectToAction(nameof(Detay), new { id = musaitlik.VeterinerId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MusaitlikSil(int id)
    {
        var musaitlik = await db.Musaitlikler.FindAsync(id);
        if (musaitlik == null)
            return NotFound();

        db.Musaitlikler.Remove(musaitlik);
        await db.SaveChangesAsync();
        TempData["Mesaj"] = "Çalışma saati silindi.";
        return RedirectToAction(nameof(Detay), new { id = musaitlik.VeterinerId });
    }

    public async Task<IActionResult> Ekle()
    {
        await HizmetListesiniHazirla();
        return View(new Veteriner());
    }

    // hizmetIdleri: formdaki işaretli checkbox'ların değerleri
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ekle([Bind("AdSoyad,UzmanlikAlani")] Veteriner veteriner, int[] hizmetIdleri)
    {
        if (!ModelState.IsValid)
        {
            await HizmetListesiniHazirla(hizmetIdleri);
            return View(veteriner);
        }

        veteriner.Hizmetler = await db.Hizmetler.Where(h => hizmetIdleri.Contains(h.Id)).ToListAsync();
        db.Veterinerler.Add(veteriner);
        await db.SaveChangesAsync();
        TempData["Mesaj"] = "Veteriner eklendi.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Duzenle(int id)
    {
        var veteriner = await db.Veterinerler.Include(v => v.Hizmetler).FirstOrDefaultAsync(v => v.Id == id);
        if (veteriner == null)
            return NotFound();

        await HizmetListesiniHazirla(veteriner.Hizmetler.Select(h => h.Id).ToArray());
        return View(veteriner);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, [Bind("Id,AdSoyad,UzmanlikAlani")] Veteriner form, int[] hizmetIdleri)
    {
        if (id != form.Id)
            return BadRequest();
        if (!ModelState.IsValid)
        {
            await HizmetListesiniHazirla(hizmetIdleri);
            return View(form);
        }

        var veteriner = await db.Veterinerler.Include(v => v.Hizmetler).FirstOrDefaultAsync(v => v.Id == id);
        if (veteriner == null)
            return NotFound();

        veteriner.AdSoyad = form.AdSoyad;
        veteriner.UzmanlikAlani = form.UzmanlikAlani;
        // Hizmet listesini formda seçilenlerle değiştir
        veteriner.Hizmetler = await db.Hizmetler.Where(h => hizmetIdleri.Contains(h.Id)).ToListAsync();

        await db.SaveChangesAsync();
        TempData["Mesaj"] = "Veteriner güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Sil(int id)
    {
        var veteriner = await db.Veterinerler.FindAsync(id);
        if (veteriner == null)
            return NotFound();
        return View(veteriner);
    }

    [HttpPost, ActionName("Sil")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SilOnay(int id)
    {
        var veteriner = await db.Veterinerler.FindAsync(id);
        if (veteriner == null)
            return NotFound();

        if (await db.Randevular.AnyAsync(r => r.VeterinerId == id))
        {
            TempData["Hata"] = "Bu hekime ait randevular olduğu için silinemez.";
            return RedirectToAction(nameof(Index));
        }

        db.Veterinerler.Remove(veteriner);
        await db.SaveChangesAsync();
        TempData["Mesaj"] = "Veteriner silindi.";
        return RedirectToAction(nameof(Index));
    }

    // Formdaki hizmet checkbox'ları için tüm hizmetleri ve seçili olanları View'a gönderir.
    private async Task HizmetListesiniHazirla(int[]? seciliIdler = null)
    {
        ViewBag.Hizmetler = await db.Hizmetler.OrderBy(h => h.Ad).ToListAsync();
        ViewBag.SeciliHizmetIdleri = seciliIdler ?? Array.Empty<int>();
    }
}
