namespace VetKlinik.DTOs;

public class HizmetCiroKalemiApiDto
{
    public int HizmetId { get; set; }
    public string HizmetAdi { get; set; } = string.Empty;
    public int RandevuSayisi { get; set; }
    public decimal ToplamCiro { get; set; }
}

public class HizmetCiroRaporuApiDto
{
    public int ToplamRandevu { get; set; }
    public decimal GenelToplamCiro { get; set; }
    public List<HizmetCiroKalemiApiDto> Hizmetler { get; set; } = new();
}
