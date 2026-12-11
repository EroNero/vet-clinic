using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Controllers;

// Admin paneli: özet bilgiler ve yönetim sayfalarına bağlantılar.
// [Authorize(Roles = ...)]: bu controller'a sadece Admin rolündekiler girebilir.
[Authorize(Roles = Roller.Admin)]
public class AdminController(ApplicationDbContext db) : Controller
{
    public async Task<IActionResult> Index()
    {
        ViewBag.HizmetSayisi = await db.Hizmetler.CountAsync();
        ViewBag.VeterinerSayisi = await db.Veterinerler.CountAsync();
        ViewBag.EvcilHayvanSayisi = await db.EvcilHayvanlar.CountAsync();
        ViewBag.BekleyenRandevuSayisi = await db.Randevular.CountAsync(r => r.Durum == RandevuDurumu.Bekliyor);
        return View();
    }
}
