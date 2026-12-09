namespace VetKlinik.ViewModels;

public class HizmetCiroRaporuViewModel
{
    public int HizmetId { get; set; }
    public string HizmetAdi { get; set; } = string.Empty;
    public int RandevuSayisi { get; set; }
    public decimal ToplamCiro { get; set; }
}
