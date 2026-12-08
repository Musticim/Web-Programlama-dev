namespace VetKlinik.Models;

public static class GunYardimcisi
{
    public static readonly (DayOfWeek Gun, string Ad)[] SiraliGunler =
    {
        (DayOfWeek.Monday, "Pazartesi"),
        (DayOfWeek.Tuesday, "Salı"),
        (DayOfWeek.Wednesday, "Çarşamba"),
        (DayOfWeek.Thursday, "Perşembe"),
        (DayOfWeek.Friday, "Cuma"),
        (DayOfWeek.Saturday, "Cumartesi"),
        (DayOfWeek.Sunday, "Pazar")
    };

    public static string TurkceAd(DayOfWeek gun) => gun switch
    {
        DayOfWeek.Monday => "Pazartesi",
        DayOfWeek.Tuesday => "Salı",
        DayOfWeek.Wednesday => "Çarşamba",
        DayOfWeek.Thursday => "Perşembe",
        DayOfWeek.Friday => "Cuma",
        DayOfWeek.Saturday => "Cumartesi",
        DayOfWeek.Sunday => "Pazar",
        _ => gun.ToString()
    };

    public static int SiraNo(DayOfWeek gun) => gun == DayOfWeek.Sunday ? 7 : (int)gun;
}
