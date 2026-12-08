using VetKlinik.Models;
using VetKlinik.ViewModels;

namespace VetKlinik.Services;

public interface IVeterinerService
{
    Task<List<Veteriner>> TumunuGetirAsync(int? hizmetId = null, string? uzmanlik = null);
    Task<Veteriner?> DetayGetirAsync(int id);
    Task<IslemSonucu> EkleAsync(VeterinerEkleViewModel model);
    Task<IslemSonucu> GuncelleAsync(int id, VeterinerDuzenleViewModel model);
    Task<IslemSonucu> SilAsync(int id);
    Task<IslemSonucu> MusaitlikEkleAsync(MusaitlikEkleViewModel model);
    Task<IslemSonucu> MusaitlikSilAsync(int musaitlikId, int veterinerId);
}
