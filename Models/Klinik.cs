using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models;

public class Klinik
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Klinik adı zorunludur.")]
    [StringLength(120)]
    public string Ad { get; set; } = string.Empty;

    [StringLength(250)]
    public string Adres { get; set; } = string.Empty;

    [StringLength(20)]
    public string Telefon { get; set; } = string.Empty;

    public TimeSpan AcilisSaati { get; set; } = new TimeSpan(9, 0, 0);

    public TimeSpan KapanisSaati { get; set; } = new TimeSpan(18, 0, 0);

    public List<Hizmet> Hizmetler { get; set; } = new();
    public List<Veteriner> Veterinerler { get; set; } = new();
}
