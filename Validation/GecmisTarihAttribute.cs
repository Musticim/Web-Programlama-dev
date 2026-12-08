using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Validation;

public class GecmisTarihAttribute : ValidationAttribute
{
    public GecmisTarihAttribute()
    {
        ErrorMessage = "Tarih bugünden ileri bir tarih olamaz.";
    }

    public override bool IsValid(object? value)
    {
        if (value == null)
            return true;

        if (value is DateOnly d)
            return d <= DateOnly.FromDateTime(DateTime.Today);

        if (value is DateTime dt)
            return dt.Date <= DateTime.Today;

        return false;
    }
}
