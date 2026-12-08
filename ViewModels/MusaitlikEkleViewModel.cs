using System.ComponentModel.DataAnnotations;

namespace VetKlinik.ViewModels;

public class MusaitlikEkleViewModel : IValidatableObject
{
    public int VeterinerId { get; set; }

    [Required(ErrorMessage = "Gün seçimi zorunludur.")]
    [Display(Name = "Gün")]
    public DayOfWeek Gun { get; set; } = DayOfWeek.Monday;

    [Required(ErrorMessage = "Başlangıç saati zorunludur.")]
    [Display(Name = "Başlangıç Saati")]
    public TimeSpan BaslangicSaati { get; set; } = new TimeSpan(9, 0, 0);

    [Required(ErrorMessage = "Bitiş saati zorunludur.")]
    [Display(Name = "Bitiş Saati")]
    public TimeSpan BitisSaati { get; set; } = new TimeSpan(17, 0, 0);

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (BitisSaati <= BaslangicSaati)
        {
            yield return new ValidationResult(
                "Bitiş saati, başlangıç saatinden sonra olmalıdır.",
                new[] { nameof(BitisSaati) });
        }
    }
}
