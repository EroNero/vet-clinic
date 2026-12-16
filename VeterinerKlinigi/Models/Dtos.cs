using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Models;

// DTO (Data Transfer Object): API'nin dışarıya döndürdüğü sade veri sınıfları.
// Entity'yi doğrudan döndürmüyoruz; böylece gereksiz/gizli alanlar (ör. SahipId,
// ilişkili tüm tablolar) dışarı sızmaz ve döngüsel referans sorunu olmaz.

public record VeterinerDto(int Id, string AdSoyad, string UzmanlikAlani, List<string> Hizmetler);

public record UygunHekimDto(int VeterinerId, string VeterinerAdi, List<string> BosSaatler);

public record AsiDto(string AsiAdi, DateOnly YapildigiTarih, DateOnly? SonrakiDozTarihi);

public record AsiTakvimiDto(int EvcilHayvanId, string HayvanAdi, List<AsiDto> Gecmis, List<AsiDto> Yaklasan);

public record HizmetRaporDto(string HizmetAdi, int RandevuSayisi, decimal Ciro);

public record RandevuDto(int Id, string HayvanAdi, string HizmetAdi, string VeterinerAdi,
    DateTime Baslangic, DateTime Bitis, decimal Ucret, string Durum, string? MuayeneNotu);

// API'ye gelen istek gövdesi (POST /api/randevular)
public class RandevuOlusturDto
{
    [Required] public int? EvcilHayvanId { get; set; }
    [Required] public int? VeterinerId { get; set; }
    [Required] public int? HizmetId { get; set; }
    [Required] public DateTime? Baslangic { get; set; }
}
