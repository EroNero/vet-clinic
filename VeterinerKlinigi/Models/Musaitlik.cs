using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Models;

// Hekimin haftanın bir gününde çalıştığı saat aralığı.
// Örnek: Pazartesi 09:00 - 17:00
public class Musaitlik
{
    public int Id { get; set; }

    public int VeterinerId { get; set; }
    public Veteriner? Veteriner { get; set; }

    [Display(Name = "Gün")]
    public DayOfWeek Gun { get; set; }

    [Display(Name = "Başlangıç Saati")]
    public TimeOnly BaslangicSaati { get; set; }

    [Display(Name = "Bitiş Saati")]
    public TimeOnly BitisSaati { get; set; }
}
