using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Controllers;

// Hizmet CRUD (listele, ekle, düzenle, sil). Sadece Admin.
[Authorize(Roles = Roller.Admin)]
public class HizmetController(ApplicationDbContext db) : Controller
{
    // Listele
    public async Task<IActionResult> Index()
    {
        var hizmetler = await db.Hizmetler.OrderBy(h => h.Ad).ToListAsync();
        return View(hizmetler);
    }

    // Ekle (formu göster)
    public IActionResult Ekle()
    {
        return View(new Hizmet());
    }

    // Ekle (formu kaydet)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ekle([Bind("Ad,SureDakika,Ucret")] Hizmet hizmet)
    {
        if (!ModelState.IsValid)
            return View(hizmet);

        db.Hizmetler.Add(hizmet);
        await db.SaveChangesAsync();
        TempData["Mesaj"] = "Hizmet eklendi.";
        return RedirectToAction(nameof(Index));
    }

    // Düzenle (formu göster)
    public async Task<IActionResult> Duzenle(int id)
    {
        var hizmet = await db.Hizmetler.FindAsync(id);
        if (hizmet == null)
            return NotFound();
        return View(hizmet);
    }

    // Düzenle (formu kaydet)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, [Bind("Id,Ad,SureDakika,Ucret")] Hizmet hizmet)
    {
        if (id != hizmet.Id)
            return BadRequest();
        if (!ModelState.IsValid)
            return View(hizmet);

        db.Hizmetler.Update(hizmet);
        await db.SaveChangesAsync();
        TempData["Mesaj"] = "Hizmet güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    // Sil (onay sayfası)
    public async Task<IActionResult> Sil(int id)
    {
        var hizmet = await db.Hizmetler.FindAsync(id);
        if (hizmet == null)
            return NotFound();
        return View(hizmet);
    }

    // Sil (onaylandı)
    [HttpPost, ActionName("Sil")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SilOnay(int id)
    {
        var hizmet = await db.Hizmetler.FindAsync(id);
        if (hizmet == null)
            return NotFound();

        // Randevusu olan hizmet silinemez (geçmiş kayıtlar bozulmasın).
        if (await db.Randevular.AnyAsync(r => r.HizmetId == id))
        {
            TempData["Hata"] = "Bu hizmete ait randevular olduğu için silinemez.";
            return RedirectToAction(nameof(Index));
        }

        db.Hizmetler.Remove(hizmet);
        await db.SaveChangesAsync();
        TempData["Mesaj"] = "Hizmet silindi.";
        return RedirectToAction(nameof(Index));
    }
}
