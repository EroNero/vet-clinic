using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Data;

// Uygulama her açıldığında çalışır:
// veritabanını günceller, rolleri ve admin hesabını yoksa oluşturur.
public static class BaslangicVerisi
{
    public static async Task OlusturAsync(IServiceProvider servisler)
    {
        var db = servisler.GetRequiredService<ApplicationDbContext>();
        var rolYonetici = servisler.GetRequiredService<RoleManager<IdentityRole>>();
        var kullaniciYonetici = servisler.GetRequiredService<UserManager<Kullanici>>();

        // Bekleyen migration varsa uygula (veritabanı yoksa oluşturur).
        await db.Database.MigrateAsync();

        // 1) Roller
        foreach (var rol in new[] { Roller.Admin, Roller.Veteriner, Roller.Uye })
        {
            if (!await rolYonetici.RoleExistsAsync(rol))
                await rolYonetici.CreateAsync(new IdentityRole(rol));
        }

        // 2) Admin hesabı (ödevde istenen bilgiler)
        const string adminEmail = "b241210003@sakarya.edu.tr";
        if (await kullaniciYonetici.FindByEmailAsync(adminEmail) == null)
        {
            var admin = new Kullanici
            {
                UserName = adminEmail,
                Email = adminEmail,
                AdSoyad = "Admin",
                EmailConfirmed = true
            };
            await kullaniciYonetici.CreateAsync(admin, "sau");
            await kullaniciYonetici.AddToRoleAsync(admin, Roller.Admin);
        }

        // 3) Örnek veriler (sadece veritabanı boşsa): denemeyi ve sunumu kolaylaştırır.
        if (!await db.Hizmetler.AnyAsync())
            await OrnekVerileriEkle(db, kullaniciYonetici);
    }

    private static async Task OrnekVerileriEkle(ApplicationDbContext db, UserManager<Kullanici> kullaniciYonetici)
    {
        var muayene = new Hizmet { Ad = "Genel Muayene", SureDakika = 30, Ucret = 500 };
        var asi = new Hizmet { Ad = "Aşı Uygulaması", SureDakika = 15, Ucret = 350 };
        var kisir = new Hizmet { Ad = "Kısırlaştırma", SureDakika = 90, Ucret = 3000 };
        var dis = new Hizmet { Ad = "Diş Temizliği", SureDakika = 45, Ucret = 1200 };
        var tiras = new Hizmet { Ad = "Tıraş ve Bakım", SureDakika = 60, Ucret = 600 };
        db.Hizmetler.AddRange(muayene, asi, kisir, dis, tiras);

        var vet1 = new Veteriner
        {
            AdSoyad = "Dr. Ayşe Yılmaz",
            UzmanlikAlani = "Küçük hayvan",
            Hizmetler = { muayene, asi, dis }
        };
        var vet2 = new Veteriner
        {
            AdSoyad = "Dr. Mehmet Demir",
            UzmanlikAlani = "Cerrahi",
            Hizmetler = { muayene, kisir, tiras }
        };

        // Hafta içi 09:00 - 17:00 çalışıyorlar
        foreach (var gun in new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday })
        {
            vet1.Musaitlikler.Add(new Musaitlik { Gun = gun, BaslangicSaati = new TimeOnly(9, 0), BitisSaati = new TimeOnly(17, 0) });
            vet2.Musaitlikler.Add(new Musaitlik { Gun = gun, BaslangicSaati = new TimeOnly(9, 0), BitisSaati = new TimeOnly(17, 0) });
        }

        // Hekimlerin giriş hesapları
        vet1.KullaniciId = await HesapOlustur(kullaniciYonetici, "ayse@klinik.com", "123", vet1.AdSoyad, Roller.Veteriner);
        vet2.KullaniciId = await HesapOlustur(kullaniciYonetici, "mehmet@klinik.com", "123", vet2.AdSoyad, Roller.Veteriner);

        db.Veterinerler.AddRange(vet1, vet2);
        await db.SaveChangesAsync();
    }

    private static async Task<string> HesapOlustur(UserManager<Kullanici> kullaniciYonetici, string email, string sifre, string adSoyad, string rol)
    {
        var kullanici = new Kullanici { UserName = email, Email = email, AdSoyad = adSoyad, EmailConfirmed = true };
        await kullaniciYonetici.CreateAsync(kullanici, sifre);
        await kullaniciYonetici.AddToRoleAsync(kullanici, rol);
        return kullanici.Id;
    }
}
