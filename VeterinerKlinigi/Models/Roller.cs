namespace VeterinerKlinigi.Models;

// Rol adlarını tek yerde tutuyoruz; böylece kodda "Admin" yazarken yazım hatası yapılmaz.
public static class Roller
{
    public const string Admin = "Admin";
    public const string Veteriner = "Veteriner";
    public const string Uye = "Uye";
}
