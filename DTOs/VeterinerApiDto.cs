namespace VetKlinik.DTOs;

public class MusaitlikApiDto
{
    public string Gun { get; set; } = string.Empty;
    public string Baslangic { get; set; } = string.Empty;
    public string Bitis { get; set; } = string.Empty;
}

public class VeterinerApiDto
{
    public int Id { get; set; }
    public string AdSoyad { get; set; } = string.Empty;
    public string UzmanlikAlani { get; set; } = string.Empty;
    public string? Telefon { get; set; }
    public string? Email { get; set; }
    public List<string> Hizmetler { get; set; } = new();
    public List<MusaitlikApiDto> Musaitlikler { get; set; } = new();
}
