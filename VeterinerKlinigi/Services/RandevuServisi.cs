using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Services;

// Boş bir randevu saati
public record UygunSaat(int VeterinerId, string VeterinerAdi, DateTime Baslangic, DateTime Bitis);

// Randevu oluşturma sonucu: başarılı mı, değilse nedeni ne?
public record RandevuSonucu(bool Basarili, string Mesaj, Randevu? Randevu = null);

// Randevu iş kuralları. MVC sayfası, REST API ve MCP araçları bu servisi kullanır.
public class RandevuServisi(ApplicationDbContext db)
{
    // Boş saatler kaç dakikada bir listelensin
    private const int SaatAraligiDakika = 30;

    // Reddedilmemiş randevular hekimin zamanını doldurur.
    private IQueryable<Randevu> AktifRandevular() =>
        db.Randevular.Where(r => r.Durum != RandevuDurumu.Reddedildi);

    // Seçilen gün ve hizmet için, o hizmeti veren hekimlerin boş saatlerini döner.
    public async Task<List<UygunSaat>> UygunSaatleriGetirAsync(int hizmetId, DateOnly tarih)
    {
        var hizmet = await db.Hizmetler.FindAsync(hizmetId);
        if (hizmet == null)
            return new List<UygunSaat>();

        var gun = tarih.DayOfWeek;

        // Bu hizmeti veren hekimler + sadece o güne ait çalışma saatleri
        var veterinerler = await db.Veterinerler
            .Where(v => v.Hizmetler.Any(h => h.Id == hizmetId))
            .Include(v => v.Musaitlikler.Where(m => m.Gun == gun))
            .ToListAsync();

        // O günkü dolu randevular
        var gunBasi = tarih.ToDateTime(TimeOnly.MinValue);
        var gunSonu = gunBasi.AddDays(1);
        var doluRandevular = await AktifRandevular()
            .Where(r => r.Baslangic < gunSonu && r.Bitis > gunBasi)
            .ToListAsync();

        var sonuc = new List<UygunSaat>();
        foreach (var vet in veterinerler)
        {
            foreach (var mesai in vet.Musaitlikler)
            {
                var baslangic = tarih.ToDateTime(mesai.BaslangicSaati);
                var mesaiSonu = tarih.ToDateTime(mesai.BitisSaati);

                // Hizmet süresi mesai bitişini geçmeyecek şekilde saatleri dene
                while (baslangic.AddMinutes(hizmet.SureDakika) <= mesaiSonu)
                {
                    var bitis = baslangic.AddMinutes(hizmet.SureDakika);
                    bool dolu = doluRandevular.Any(r => r.VeterinerId == vet.Id && Cakisiyor(r, baslangic, bitis));

                    if (!dolu && baslangic > DateTime.Now)
                        sonuc.Add(new UygunSaat(vet.Id, vet.AdSoyad, baslangic, bitis));

                    baslangic = baslangic.AddMinutes(SaatAraligiDakika);
                }
            }
        }

        return sonuc.OrderBy(s => s.Baslangic).ThenBy(s => s.VeterinerAdi).ToList();
    }

    // Randevu oluşturur ("Bekliyor" durumunda). Kurallara uymuyorsa nedenini döner.
    public async Task<RandevuSonucu> RandevuOlusturAsync(string kullaniciId, int evcilHayvanId, int veterinerId, int hizmetId, DateTime baslangic)
    {
        // 1) Hayvan bu kullanıcıya mı ait?
        var hayvan = await db.EvcilHayvanlar.FirstOrDefaultAsync(h => h.Id == evcilHayvanId && h.SahipId == kullaniciId);
        if (hayvan == null)
            return new RandevuSonucu(false, "Evcil hayvan bulunamadı.");

        var hizmet = await db.Hizmetler.FindAsync(hizmetId);
        if (hizmet == null)
            return new RandevuSonucu(false, "Hizmet bulunamadı.");

        var vet = await db.Veterinerler
            .Include(v => v.Hizmetler)
            .Include(v => v.Musaitlikler)
            .FirstOrDefaultAsync(v => v.Id == veterinerId);
        if (vet == null)
            return new RandevuSonucu(false, "Hekim bulunamadı.");

        // 2) Hekim bu hizmeti veriyor mu?
        if (!vet.Hizmetler.Any(h => h.Id == hizmetId))
            return new RandevuSonucu(false, $"{vet.AdSoyad} '{hizmet.Ad}' hizmetini vermiyor.");

        // 3) Geçmiş bir saat mi?
        if (baslangic <= DateTime.Now)
            return new RandevuSonucu(false, "Geçmiş bir saate randevu alınamaz.");

        // 4) Hizmet süresi dahil, hekimin çalışma saatleri içinde mi?
        var bitis = baslangic.AddMinutes(hizmet.SureDakika);
        var basSaat = TimeOnly.FromDateTime(baslangic);
        var bitSaat = TimeOnly.FromDateTime(bitis);
        bool mesaideMi = bitis.Date == baslangic.Date && vet.Musaitlikler.Any(m =>
            m.Gun == baslangic.DayOfWeek && m.BaslangicSaati <= basSaat && bitSaat <= m.BitisSaati);
        if (!mesaideMi)
            return new RandevuSonucu(false,
                $"{vet.AdSoyad} {baslangic:dd.MM.yyyy HH:mm} - {bitis:HH:mm} arasında çalışmıyor. " +
                $"({GunAdlari.Turkce(baslangic.DayOfWeek)} çalışma saatleri: {MesaiMetni(vet, baslangic.DayOfWeek)})");

        // 5) Hekimin o saatte başka randevusu var mı?
        var hekimCakisma = await AktifRandevular()
            .FirstOrDefaultAsync(r => r.VeterinerId == veterinerId && r.Baslangic < bitis && baslangic < r.Bitis);
        if (hekimCakisma != null)
            return new RandevuSonucu(false,
                $"{vet.AdSoyad} {hekimCakisma.Baslangic:HH:mm} - {hekimCakisma.Bitis:HH:mm} arasında başka bir randevuda.");

        // 6) Hayvanın o saatte başka randevusu var mı?
        bool hayvanCakisma = await AktifRandevular()
            .AnyAsync(r => r.EvcilHayvanId == evcilHayvanId && r.Baslangic < bitis && baslangic < r.Bitis);
        if (hayvanCakisma)
            return new RandevuSonucu(false, $"{hayvan.Ad} için bu saatlerde zaten bir randevu var.");

        var randevu = new Randevu
        {
            EvcilHayvanId = evcilHayvanId,
            VeterinerId = veterinerId,
            HizmetId = hizmetId,
            Baslangic = baslangic,
            Bitis = bitis,
            Ucret = hizmet.Ucret,          // randevu anındaki ücret saklanır
            Durum = RandevuDurumu.Bekliyor
        };
        db.Randevular.Add(randevu);
        await db.SaveChangesAsync();

        return new RandevuSonucu(true,
            $"{hayvan.Ad} için {baslangic:dd.MM.yyyy HH:mm} randevusu oluşturuldu. Onay bekliyor.", randevu);
    }

    // İki zaman aralığı çakışıyor mu? (A başlangıcı < B bitişi VE B başlangıcı < A bitişi)
    private static bool Cakisiyor(Randevu r, DateTime baslangic, DateTime bitis) =>
        r.Baslangic < bitis && baslangic < r.Bitis;

    private static string MesaiMetni(Veteriner vet, DayOfWeek gun)
    {
        var saatler = vet.Musaitlikler
            .Where(m => m.Gun == gun)
            .OrderBy(m => m.BaslangicSaati)
            .Select(m => $"{m.BaslangicSaati:HH:mm}-{m.BitisSaati:HH:mm}")
            .ToList();
        return saatler.Count == 0 ? "çalışmıyor" : string.Join(", ", saatler);
    }
}
