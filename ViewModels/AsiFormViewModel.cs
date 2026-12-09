using System.ComponentModel.DataAnnotations;
using VetKlinik.Validation;

namespace VetKlinik.ViewModels;

public class AsiFormViewModel : IValidatableObject
{
    public int Id { get; set; }
    public int EvcilHayvanId { get; set; }
    public string? EvcilHayvanAdi { get; set; }

    [Required(ErrorMessage = "Aşı adı zorunludur.")]
    [StringLength(100)]
    [Display(Name = "Aşı Adı")]
    public string AsiAdi { get; set; } = string.Empty;

    [Required(ErrorMessage = "Yapıldığı tarih zorunludur.")]
    [GecmisTarih(ErrorMessage = "Aşının yapıldığı tarih bugünden ileri olamaz.")]
    [Display(Name = "Yapıldığı Tarih")]
    public DateOnly YapildigiTarih { get; set; } = DateOnly.FromDateTime(DateTime.Today);

    [Display(Name = "Sonraki Doz Tarihi")]
    public DateOnly? SonrakiDozTarihi { get; set; }

    [StringLength(300)]
    [Display(Name = "Notlar")]
    public string? Notlar { get; set; }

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
