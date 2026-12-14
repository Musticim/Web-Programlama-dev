namespace VetKlinik.ViewModels;

public class KullaniciOzetViewModel
{
    public string Id { get; set; } = string.Empty;
    public string AdSoyad { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Telefon { get; set; } = "-";
    public string Rol { get; set; } = string.Empty;
    public int EvcilHayvanSayisi { get; set; }
    public int RandevuSayisi { get; set; }
}
