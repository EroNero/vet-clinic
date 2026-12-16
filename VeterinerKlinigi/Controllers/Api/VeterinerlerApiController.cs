using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Controllers.Api;

// [ApiController]: model doğrulaması başarısızsa otomatik 400 döner.
// Bu uçlar herkese açık (klinik hekim listesi gizli bir bilgi değil).
[ApiController]
[Route("api/veterinerler")]
public class VeterinerlerApiController(ApplicationDbContext db, RandevuServisi randevuServisi) : ControllerBase
{
    // GET /api/veterinerler                    -> tüm hekimler
    // GET /api/veterinerler?uzmanlik=cerrahi   -> uzmanlığa göre filtre
    [HttpGet]
    public async Task<ActionResult<List<VeterinerDto>>> Listele(string? uzmanlik)
    {
        var sorgu = db.Veterinerler.AsQueryable();

        if (!string.IsNullOrWhiteSpace(uzmanlik))
            sorgu = sorgu.Where(v => v.UzmanlikAlani.ToLower().Contains(uzmanlik.ToLower()));

        // LINQ Select ile entity -> DTO dönüşümü (SQL'de sadece gereken kolonlar çekilir)
        var sonuc = await sorgu
            .OrderBy(v => v.AdSoyad)
            .Select(v => new VeterinerDto(v.Id, v.AdSoyad, v.UzmanlikAlani, v.Hizmetler.Select(h => h.Ad).ToList()))
            .ToListAsync();

        return Ok(sonuc); // 200
    }

    // GET /api/veterinerler/uygun?hizmetId=1&tarih=2026-12-21
    // Belirli bir tarihte, seçilen hizmet için uygun hekimler ve boş saatleri
    [HttpGet("uygun")]
    public async Task<ActionResult<List<UygunHekimDto>>> Uygun(int hizmetId, DateOnly? tarih)
    {
        if (tarih == null)
            return BadRequest(new { mesaj = "tarih parametresi zorunludur (yyyy-MM-dd)." }); // 400

        if (!await db.Hizmetler.AnyAsync(h => h.Id == hizmetId))
            return NotFound(new { mesaj = "Hizmet bulunamadı." }); // 404

        var saatler = await randevuServisi.UygunSaatleriGetirAsync(hizmetId, tarih.Value);

        // LINQ GroupBy: boş saatleri hekime göre grupla
        var sonuc = saatler
            .GroupBy(s => new { s.VeterinerId, s.VeterinerAdi })
            .Select(g => new UygunHekimDto(g.Key.VeterinerId, g.Key.VeterinerAdi,
                g.Select(s => s.Baslangic.ToString("HH:mm")).ToList()))
            .ToList();

        return Ok(sonuc);
    }
}
