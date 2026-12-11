using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Controllers;

// Veteriner hekim CRUD. Sadece Admin.
[Authorize(Roles = Roller.Admin)]
public class VeterinerController(ApplicationDbContext db) : Controller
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
