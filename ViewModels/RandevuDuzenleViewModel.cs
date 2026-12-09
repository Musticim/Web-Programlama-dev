using System.ComponentModel.DataAnnotations;

namespace VetKlinik.ViewModels;

public class RandevuDuzenleViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Evcil hayvan seçimi zorunludur.")]
    [Display(Name = "Evcil Hayvan")]
    public int EvcilHayvanId { get; set; }

    [Required(ErrorMessage = "Hizmet seçimi zorunludur.")]
    [Display(Name = "Hizmet")]
    public int HizmetId { get; set; }

    [Required(ErrorMessage = "Veteriner hekim seçimi zorunludur.")]
    [Display(Name = "Veteriner Hekim")]
    public int VeterinerId { get; set; }

    [Required(ErrorMessage = "Tarih ve saat seçimi zorunludur.")]
    [Display(Name = "Tarih ve Saat")]
    public DateTime TarihSaat { get; set; }
}
