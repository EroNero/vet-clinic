namespace VeterinerKlinigi.Models;

// DayOfWeek İngilizce (Monday...) olduğu için ekranda Türkçe gün adı göstermek için.
public static class GunAdlari
{
    public static string Turkce(DayOfWeek gun) => gun switch
    {
        DayOfWeek.Monday => "Pazartesi",
        DayOfWeek.Tuesday => "Salı",
        DayOfWeek.Wednesday => "Çarşamba",
        DayOfWeek.Thursday => "Perşembe",
        DayOfWeek.Friday => "Cuma",
        DayOfWeek.Saturday => "Cumartesi",
        _ => "Pazar"
    };

    // Pazartesiden başlayan sıralı liste (açılır menüler için)
    public static readonly DayOfWeek[] HaftaSirasi =
    {
        DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday,
        DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday
    };
}
