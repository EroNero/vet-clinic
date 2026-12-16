using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Controllers.Api;

[ApiController]
[Route("api/evcilhayvanlar")]
[Authorize(Roles = Roller.Uye + "," + Roller.Admin)]
public class EvcilHayvanlarApiController(ApplicationDbContext db, AsiServisi asiServisi) : ControllerBase
{
    // GET /api/evcilhayvanlar/5/asilar
    // Bir evcil hayvanın aşı geçmişi ve yaklaşan aşıları
    [HttpGet("{id}/asilar")]
    public async Task<ActionResult<AsiTakvimiDto>> Asilar(int id)
    {
        var kullaniciId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        // Üye sadece kendi hayvanını sorgulayabilir; başkasınınki için 404.
        var hayvan = await db.EvcilHayvanlar.FirstOrDefaultAsync(h =>
            h.Id == id && (User.IsInRole(Roller.Admin) || h.SahipId == kullaniciId));
        if (hayvan == null)
            return NotFound(new { mesaj = "Evcil hayvan bulunamadı." });

        var takvim = await asiServisi.TakvimGetirAsync(id);

        return Ok(new AsiTakvimiDto(
            hayvan.Id,
            hayvan.Ad,
            takvim.Gecmis.Select(a => new AsiDto(a.AsiAdi, a.YapildigiTarih, a.SonrakiDozTarihi)).ToList(),
            takvim.Yaklasan.Select(a => new AsiDto(a.AsiAdi, a.YapildigiTarih, a.SonrakiDozTarihi)).ToList()));
    }
}
