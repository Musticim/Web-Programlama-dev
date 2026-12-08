using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models;

public class Klinik : IValidatableObject
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Klinik adı zorunludur.")]
    [StringLength(120)]
    public string Ad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Adres zorunludur.")]
    [StringLength(250)]
    public string Adres { get; set; } = string.Empty;

    [Required(ErrorMessage = "Telefon zorunludur.")]
    [StringLength(20)]
    public string Telefon { get; set; } = string.Empty;

    public TimeSpan AcilisSaati { get; set; } = new TimeSpan(9, 0, 0);

    public TimeSpan KapanisSaati { get; set; } = new TimeSpan(18, 0, 0);

    public List<Hizmet> Hizmetler { get; set; } = new();
    public List<Veteriner> Veterinerler { get; set; } = new();

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (KapanisSaati <= AcilisSaati)
        {
            yield return new ValidationResult(
                "Kapanış saati, açılış saatinden sonra olmalıdır.",
                new[] { nameof(KapanisSaati) });
        }
    }
}
