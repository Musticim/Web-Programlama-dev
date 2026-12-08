using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models;

public class VeterinerMusaitlik : IValidatableObject
{
    public int Id { get; set; }

    public int VeterinerId { get; set; }
    public Veteriner? Veteriner { get; set; }

    public DayOfWeek Gun { get; set; }
    public TimeSpan BaslangicSaati { get; set; }
    public TimeSpan BitisSaati { get; set; }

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
