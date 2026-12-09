using VetKlinik.Models;

namespace VetKlinik.ViewModels;

public class AdminPanelViewModel
{
    public string KlinikAdi { get; set; } = string.Empty;
    public TimeSpan AcilisSaati { get; set; }
    public TimeSpan KapanisSaati { get; set; }
    public int HizmetSayisi { get; set; }
    public int VeterinerSayisi { get; set; }
    public int EvcilHayvanSayisi { get; set; }
    public int ToplamRandevuSayisi { get; set; }
    public int BekleyenRandevuSayisi { get; set; }
    public List<HizmetCiroRaporuViewModel> HizmetRaporu { get; set; } = new();
    public List<Randevu> SonBekleyenRandevular { get; set; } = new();
}
