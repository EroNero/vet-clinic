using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Controllers.Api;

[ApiController]
[Route("api/raporlar")]
[Authorize(Roles = Roller.Admin)]
public class RaporlarApiController(ApplicationDbContext db) : ControllerBase
{
    // GET /api/raporlar/hizmetler?baslangic=2026-12-01&bitis=2026-12-31
    // Hizmet türüne göre randevu sayısı ve ciro (ciro = tamamlanan randevuların ücreti)
    [HttpGet("hizmetler")]
    public async Task<ActionResult<List<HizmetRaporDto>>> Hizmetler(DateOnly? baslangic, DateOnly? bitis)
    {
        if (baslangic != null && bitis != null && bitis < baslangic)
            return BadRequest(new { mesaj = "bitis, baslangic tarihinden önce olamaz." });

        var sorgu = db.Randevular.Where(r => r.Durum != RandevuDurumu.Reddedildi);

        if (baslangic != null)
            sorgu = sorgu.Where(r => r.Baslangic >= baslangic.Value.ToDateTime(TimeOnly.MinValue));
        if (bitis != null)
            sorgu = sorgu.Where(r => r.Baslangic < bitis.Value.AddDays(1).ToDateTime(TimeOnly.MinValue));

        // LINQ GroupBy + Count + Sum: SQL'de GROUP BY olarak çalışır.
        // Ciro için koşullu toplam: tamamlandıysa ücreti, değilse 0 ekle.
        var gruplar = await sorgu
            .GroupBy(r => r.Hizmet!.Ad)
            .Select(g => new
            {
                HizmetAdi = g.Key,
                RandevuSayisi = g.Count(),
                Ciro = g.Sum(r => r.Durum == RandevuDurumu.Tamamlandi ? r.Ucret : 0)
            })
            .ToListAsync();

        // Ciroya göre sırala ve DTO'ya çevir
        var rapor = gruplar
            .OrderByDescending(x => x.Ciro)
            .Select(x => new HizmetRaporDto(x.HizmetAdi, x.RandevuSayisi, x.Ciro))
            .ToList();

        return Ok(rapor);
    }
}
