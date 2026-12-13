using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Controllers;

// Evcil hayvan CRUD.
// Üye sadece KENDİ hayvanlarını görür/değiştirir; Admin hepsini görür.
[Authorize(Roles = Roller.Uye + "," + Roller.Admin)]
public class EvcilHayvanController(ApplicationDbContext db) : Controller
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
            .Include(h => h.AsiKayitlari)
            .FirstOrDefaultAsync(h => h.Id == id);
        if (hayvan == null)
            return NotFound();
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

    private void DogumTarihiniKontrolEt(EvcilHayvan hayvan)
    {
        if (hayvan.DogumTarihi > DateOnly.FromDateTime(DateTime.Today))
            ModelState.AddModelError(nameof(EvcilHayvan.DogumTarihi), "Doğum tarihi gelecekte olamaz.");
    }
}
