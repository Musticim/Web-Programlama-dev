using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models;

public class Veteriner
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Ad soyad zorunludur.")]
    [StringLength(100)]
    public string AdSoyad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Uzmanlık alanı zorunludur.")]
    [StringLength(150)]
    public string UzmanlikAlani { get; set; } = string.Empty;

    [StringLength(20)]
    public string? Telefon { get; set; }

    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
    [StringLength(100)]
    public string? Email { get; set; }

    public string? KullaniciId { get; set; }
    public ApplicationUser? Kullanici { get; set; }

    public int KlinikId { get; set; }
    public Klinik? Klinik { get; set; }

    public List<VeterinerHizmet> VeterinerHizmetler { get; set; } = new();
    public List<VeterinerMusaitlik> Musaitlikler { get; set; } = new();
    public List<Randevu> Randevular { get; set; } = new();
}
