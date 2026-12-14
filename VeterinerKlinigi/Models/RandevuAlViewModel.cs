using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Models;

// Randevu alma sayfası: önce hayvan + hizmet + tarih seçilir, sonra boş saatler listelenir.
public class RandevuAlViewModel
{
    public int? EvcilHayvanId { get; set; }
    public int? HizmetId { get; set; }
    public DateOnly? Tarih { get; set; }

    public List<EvcilHayvan> Hayvanlar { get; set; } = new();
    public List<Hizmet> Hizmetler { get; set; } = new();

    // Arama yapıldıysa dolu, yapılmadıysa null
    public List<UygunSaat>? UygunSaatler { get; set; }
}
