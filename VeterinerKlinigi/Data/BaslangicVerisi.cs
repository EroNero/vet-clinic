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
    }
}
