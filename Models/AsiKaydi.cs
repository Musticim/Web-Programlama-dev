using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models;

public class AsiKaydi
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Aşı adı zorunludur.")]
    [StringLength(100)]
    public string AsiAdi { get; set; } = string.Empty;

    public DateOnly YapildigiTarih { get; set; }
    public DateOnly? SonrakiDozTarihi { get; set; }

    [StringLength(300)]
    public string? Notlar { get; set; }

    public int EvcilHayvanId { get; set; }
    public EvcilHayvan? EvcilHayvan { get; set; }
}
