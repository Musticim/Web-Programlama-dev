using VetKlinik.Models;

namespace VetKlinik.ViewModels;

public class VeterinerMusaitlikSayfaViewModel
{
    public Veteriner Veteriner { get; set; } = null!;
    public Klinik Klinik { get; set; } = null!;
    public MusaitlikEkleViewModel YeniMusaitlik { get; set; } = new();
}
