namespace VetKlinik.DTOs;

public class AsiKaydiApiDto
{
    public int Id { get; set; }
    public string AsiAdi { get; set; } = string.Empty;
    public string YapildigiTarih { get; set; } = string.Empty;
    public string? SonrakiDozTarihi { get; set; }
    public string Durum { get; set; } = string.Empty;
    public string? Notlar { get; set; }
}

public class AsiTakvimiApiDto
{
    public int EvcilHayvanId { get; set; }
    public string HayvanAdi { get; set; } = string.Empty;
    public string Tur { get; set; } = string.Empty;
    public string? Irk { get; set; }
    public int ToplamAsiSayisi { get; set; }
    public AsiKaydiApiDto? BirSonrakiAsi { get; set; }
    public List<AsiKaydiApiDto> GecikmisAsilar { get; set; } = new();
    public List<AsiKaydiApiDto> GelecekAsilar { get; set; } = new();
    public List<AsiKaydiApiDto> TumAsilar { get; set; } = new();
}
