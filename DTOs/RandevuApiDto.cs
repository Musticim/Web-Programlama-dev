using System.ComponentModel.DataAnnotations;

namespace VetKlinik.DTOs;

public class RandevuOlusturApiRequest
{
    [Required(ErrorMessage = "Evcil hayvan seçimi zorunludur.")]
    [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir evcil hayvan ID giriniz.")]
    public int EvcilHayvanId { get; set; }

    [Required(ErrorMessage = "Hizmet seçimi zorunludur.")]
    [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir hizmet ID giriniz.")]
    public int HizmetId { get; set; }

    [Required(ErrorMessage = "Veteriner seçimi zorunludur.")]
    [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir veteriner ID giriniz.")]
    public int VeterinerId { get; set; }

    [Required(ErrorMessage = "Randevu tarih ve saati zorunludur.")]
    public DateTime TarihSaat { get; set; }
}

public class RandevuApiDto
{
    public int Id { get; set; }
    public int EvcilHayvanId { get; set; }
    public string EvcilHayvanAdi { get; set; } = string.Empty;
    public int HizmetId { get; set; }
    public string HizmetAdi { get; set; } = string.Empty;
    public int VeterinerId { get; set; }
    public string VeterinerAdSoyad { get; set; } = string.Empty;
    public string TarihSaat { get; set; } = string.Empty;
    public int SureDakika { get; set; }
    public decimal Ucret { get; set; }
    public string Durum { get; set; } = string.Empty;
    public string? MuayeneNotu { get; set; }
}
