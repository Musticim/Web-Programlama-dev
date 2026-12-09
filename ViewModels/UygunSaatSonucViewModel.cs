namespace VetKlinik.ViewModels;

public class UygunSaatSonucViewModel
{
    public int VeterinerId { get; set; }
    public string VeterinerAdSoyad { get; set; } = string.Empty;
    public string UzmanlikAlani { get; set; } = string.Empty;
    public List<string> BosSaatler { get; set; } = new();
}
