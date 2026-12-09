using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Models;

public enum RandevuDurumu
{
    Bekliyor,
    Onaylandi,
    Reddedildi,
    Tamamlandi
}

// Bir evcil hayvan için, bir hekimden, bir hizmet için alınan randevu
public class Randevu
{
    public int Id { get; set; }

    public int EvcilHayvanId { get; set; }
    public EvcilHayvan? EvcilHayvan { get; set; }

    public int VeterinerId { get; set; }
    public Veteriner? Veteriner { get; set; }

    public int HizmetId { get; set; }
    public Hizmet? Hizmet { get; set; }

    [Display(Name = "Başlangıç")]
    public DateTime Baslangic { get; set; }

    // Baslangic + hizmet süresi. Çakışma kontrolünü kolaylaştırmak için saklıyoruz.
    [Display(Name = "Bitiş")]
    public DateTime Bitis { get; set; }

    // Hizmetin ücreti sonradan değişse bile randevudaki ücret aynı kalsın diye
    // randevu anındaki ücreti ayrıca saklıyoruz.
    [Display(Name = "Ücret (TL)")]
    public decimal Ucret { get; set; }

    [Display(Name = "Durum")]
    public RandevuDurumu Durum { get; set; } = RandevuDurumu.Bekliyor;

    [StringLength(1000)]
    [Display(Name = "Muayene Notu")]
    public string? MuayeneNotu { get; set; }
}
