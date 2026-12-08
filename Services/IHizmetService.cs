using VetKlinik.Models;
using VetKlinik.ViewModels;

namespace VetKlinik.Services;

public interface IHizmetService
{
    Task<List<Hizmet>> TumunuGetirAsync();
    Task<Hizmet?> IdIleGetirAsync(int id);
    Task<IslemSonucu> EkleAsync(HizmetFormViewModel model);
    Task<IslemSonucu> GuncelleAsync(int id, HizmetFormViewModel model);
    Task<IslemSonucu> SilAsync(int id);
}
