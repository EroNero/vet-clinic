using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Controllers.Api;

[ApiController]
[Route("api/randevular")]
[Authorize]
public class RandevularApiController(ApplicationDbContext db, RandevuServisi randevuServisi) : ControllerBase
{
    private string KullaniciId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    // MVC tarafındakiyle aynı kural: rolüne göre görebileceği randevular
    private IQueryable<Randevu> ErisilebilirRandevular()
    {
        if (User.IsInRole(Roller.Admin))
            return db.Randevular;
        if (User.IsInRole(Roller.Veteriner))
            return db.Randevular.Where(r => r.Veteriner!.KullaniciId == KullaniciId);
        return db.Randevular.Where(r => r.EvcilHayvan!.SahipId == KullaniciId);
    }

    // Entity -> DTO dönüşümü (LINQ Select içinde kullanılır)
    private static IQueryable<RandevuDto> DtoyaCevir(IQueryable<Randevu> sorgu) =>
        sorgu.Select(r => new RandevuDto(r.Id, r.EvcilHayvan!.Ad, r.Hizmet!.Ad, r.Veteriner!.AdSoyad,
            r.Baslangic, r.Bitis, r.Ucret, r.Durum.ToString(), r.MuayeneNotu));

    // GET /api/randevular?durum=Bekliyor
    [HttpGet]
    public async Task<ActionResult<List<RandevuDto>>> Listele(RandevuDurumu? durum)
    {
        var sorgu = ErisilebilirRandevular();
        if (durum != null)
            sorgu = sorgu.Where(r => r.Durum == durum);

        return Ok(await DtoyaCevir(sorgu.OrderByDescending(r => r.Baslangic)).ToListAsync());
    }

    // GET /api/randevular/5
    [HttpGet("{id}")]
    public async Task<ActionResult<RandevuDto>> Getir(int id)
    {
        var dto = await DtoyaCevir(ErisilebilirRandevular().Where(r => r.Id == id)).FirstOrDefaultAsync();
        if (dto == null)
            return NotFound(new { mesaj = "Randevu bulunamadı." }); // 404
        return Ok(dto);
    }

    // POST /api/randevular   (gövde: RandevuOlusturDto, JSON)
    [HttpPost]
    [Authorize(Roles = Roller.Uye)]
    public async Task<ActionResult<RandevuDto>> Olustur(RandevuOlusturDto istek)
    {
        // Eksik alan varsa [ApiController] zaten otomatik 400 döndürür.
        var sonuc = await randevuServisi.RandevuOlusturAsync(KullaniciId,
            istek.EvcilHayvanId!.Value, istek.VeterinerId!.Value, istek.HizmetId!.Value, istek.Baslangic!.Value);

        if (!sonuc.Basarili)
            return BadRequest(new { mesaj = sonuc.Mesaj }); // 400 + nedeni

        var dto = await DtoyaCevir(db.Randevular.Where(r => r.Id == sonuc.Randevu!.Id)).FirstAsync();

        // 201 Created + Location başlığı: /api/randevular/{id}
        return CreatedAtAction(nameof(Getir), new { id = dto.Id }, dto);
    }
}
