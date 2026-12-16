using System.Security.Cryptography;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Controllers;

// Giriş, kayıt ve çıkış işlemleri.
// UserManager: kullanıcı oluşturma, rol verme. SignInManager: giriş/çıkış (cookie).
public class HesapController(UserManager<Kullanici> userManager, SignInManager<Kullanici> signInManager) : Controller
{
    [HttpGet]
    public IActionResult Giris(string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Giris(GirisViewModel model, string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;

        // Sunucu tarafı validation: [Required] gibi kurallar sağlanmadıysa formu geri göster.
        if (!ModelState.IsValid)
            return View(model);

        var sonuc = await signInManager.PasswordSignInAsync(model.Email, model.Sifre, model.BeniHatirla, lockoutOnFailure: false);
        if (!sonuc.Succeeded)
        {
            ModelState.AddModelError("", "E-posta veya şifre hatalı.");
            return View(model);
        }

        // Url.IsLocalUrl: başka bir siteye yönlendirme saldırısını (open redirect) engeller.
        if (returnUrl != null && Url.IsLocalUrl(returnUrl))
            return Redirect(returnUrl);

        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    public IActionResult Kayit()
    {
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Kayit(KayitViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var kullanici = new Kullanici
        {
            UserName = model.Email,
            Email = model.Email,
            AdSoyad = model.AdSoyad
        };

        var sonuc = await userManager.CreateAsync(kullanici, model.Sifre);
        if (!sonuc.Succeeded)
        {
            // Örn. "bu e-posta zaten kayıtlı" hatası
            foreach (var hata in sonuc.Errors)
                ModelState.AddModelError("", hata.Description);
            return View(model);
        }

        // Siteden kayıt olan herkes "Uye" (hayvan sahibi) rolünü alır.
        await userManager.AddToRoleAsync(kullanici, Roller.Uye);
        await signInManager.SignInAsync(kullanici, isPersistent: false);

        return RedirectToAction("Index", "Home");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cikis()
    {
        await signInManager.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }

    // Profil: kullanıcı bilgileri ve MCP/API erişim anahtarı
    [Authorize]
    public async Task<IActionResult> Profil()
    {
        var kullanici = await userManager.GetUserAsync(User);
        if (kullanici == null)
            return NotFound();

        ViewBag.Roller = await userManager.GetRolesAsync(kullanici);
        return View(kullanici);
    }

    // Yeni rastgele anahtar üretir (eskisi geçersiz olur).
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize]
    public async Task<IActionResult> AnahtarOlustur()
    {
        var kullanici = await userManager.GetUserAsync(User);
        if (kullanici == null)
            return NotFound();

        // Kriptografik olarak güvenli 32 baytlık rastgele değer -> 64 karakterlik metin
        kullanici.McpAnahtari = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        await userManager.UpdateAsync(kullanici);

        TempData["Mesaj"] = "Yeni erişim anahtarı oluşturuldu.";
        return RedirectToAction(nameof(Profil));
    }

    // Yetkisi olmayan bir sayfaya girmeye çalışan kullanıcı buraya yönlenir.
    public IActionResult ErisimEngellendi()
    {
        return View();
    }
}
