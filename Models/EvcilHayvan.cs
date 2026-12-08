using System.ComponentModel.DataAnnotations;
using VetKlinik.Validation;

namespace VetKlinik.Models;

public class EvcilHayvan
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Hayvan adı zorunludur.")]
    [StringLength(60)]
    public string Ad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Tür bilgisi zorunludur.")]
    [StringLength(50)]
    public string Tur { get; set; } = string.Empty;

    [StringLength(60)]
    public string? Irk { get; set; }

    [GecmisTarih(ErrorMessage = "Doğum tarihi bugünden ileri olamaz.")]
    public DateOnly DogumTarihi { get; set; }

    [Range(0.1, 200, ErrorMessage = "Kilo 0.1 ile 200 kg arasında olmalıdır.")]
    public double Kilo { get; set; }

    [StringLength(250)]
    public string? FotografYolu { get; set; }

    [Required]
    public string SahipId { get; set; } = string.Empty;
    public ApplicationUser? Sahip { get; set; }

    public List<AsiKaydi> Asilar { get; set; } = new();
    public List<Randevu> Randevular { get; set; } = new();
}
