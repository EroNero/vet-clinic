using Microsoft.AspNetCore.Identity;

namespace VeterinerKlinigi.Models;

// Sisteme giriş yapan herkes (admin, veteriner, üye) bir Kullanici'dir.
// IdentityUser'dan miras aldığı için e-posta, şifre gibi alanlar hazır gelir,
// biz sadece AdSoyad ekliyoruz.
public class Kullanici : IdentityUser
{
    public string AdSoyad { get; set; } = "";

    // Yapay zekâ asistanının (MCP) ve API istemcilerinin bu kullanıcı adına
    // bağlanması için gizli anahtar. Profil sayfasından oluşturulur.
    public string? McpAnahtari { get; set; }

    // Üyenin sahip olduğu evcil hayvanlar
    public List<EvcilHayvan> EvcilHayvanlar { get; set; } = new();
}
