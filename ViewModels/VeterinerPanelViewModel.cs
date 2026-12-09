using VetKlinik.Models;

namespace VetKlinik.ViewModels;

public class VeterinerPanelViewModel
{
    public Veteriner Veteriner { get; set; } = null!;
    public Klinik? Klinik { get; set; }
    public List<Randevu> BekleyenRandevular { get; set; } = new();
    public List<Randevu> YaklasanOnayliRandevular { get; set; } = new();
    public List<Randevu> TamamlananRandevular { get; set; } = new();
    public int ToplamRandevuSayisi { get; set; }
    public int TamamlananRandevuSayisi { get; set; }
}
