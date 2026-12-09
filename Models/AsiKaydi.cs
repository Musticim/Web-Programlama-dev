using System.ComponentModel.DataAnnotations;
using VetKlinik.Validation;

namespace VetKlinik.Models;

public class AsiKaydi : IValidatableObject
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Aşı adı zorunludur.")]
    [StringLength(100)]
    public string AsiAdi { get; set; } = string.Empty;

    [GecmisTarih(ErrorMessage = "Aşının yapıldığı tarih bugünden ileri olamaz.")]
    public DateOnly YapildigiTarih { get; set; }
    public DateOnly? SonrakiDozTarihi { get; set; }

    [StringLength(300)]
    public string? Notlar { get; set; }

    public int EvcilHayvanId { get; set; }
    public EvcilHayvan? EvcilHayvan { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (SonrakiDozTarihi.HasValue && SonrakiDozTarihi.Value < YapildigiTarih)
        {
            yield return new ValidationResult(
                "Sonraki doz tarihi, aşının yapıldığı tarihten önce olamaz.",
                new[] { nameof(SonrakiDozTarihi) });
        }
    }
}
