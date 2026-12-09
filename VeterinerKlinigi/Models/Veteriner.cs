using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Models;

// Klinikte çalışan veteriner hekim
public class Veteriner
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Ad soyad zorunludur.")]
    [StringLength(100)]
    [Display(Name = "Ad Soyad")]
    public string AdSoyad { get; set; } = "";

    [Required(ErrorMessage = "Uzmanlık alanı zorunludur.")]
    [StringLength(100)]
    [Display(Name = "Uzmanlık Alanı")]
    public string UzmanlikAlani { get; set; } = "";

    // Hekimin sisteme giriş yaptığı kullanıcı hesabı (randevu onaylamak için)
    public string? KullaniciId { get; set; }
    public Kullanici? Kullanici { get; set; }

    // Hekimin verebildiği hizmetler (çoka çok ilişki)
    public List<Hizmet> Hizmetler { get; set; } = new();

    // Hekimin haftalık çalışma saatleri
    public List<Musaitlik> Musaitlikler { get; set; } = new();
}
