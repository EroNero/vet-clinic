using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Models;

// Hekimin muayene notu girdiği form
public class MuayeneNotuViewModel
{
    public int RandevuId { get; set; }

    [Required(ErrorMessage = "Muayene notu zorunludur.")]
    [StringLength(1000, ErrorMessage = "Muayene notu en fazla 1000 karakter olabilir.")]
    [Display(Name = "Muayene Notu")]
    public string MuayeneNotu { get; set; } = "";

    // Sadece ekranda bilgi göstermek için
    public string? HayvanAdi { get; set; }
    public string? HizmetAdi { get; set; }
    public DateTime Baslangic { get; set; }
}
