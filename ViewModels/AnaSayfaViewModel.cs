using VetKlinik.Models;

namespace VetKlinik.ViewModels;

public class AnaSayfaViewModel
{
    public Klinik? Klinik { get; set; }
    public List<Hizmet> Hizmetler { get; set; } = new();
    public List<Veteriner> Veterinerler { get; set; } = new();
    public List<AsiKaydi> YaklasanAsilar { get; set; } = new();
}
