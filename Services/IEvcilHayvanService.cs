using VetKlinik.Models;
using VetKlinik.ViewModels;

namespace VetKlinik.Services;

public interface IEvcilHayvanService
{
    Task<List<EvcilHayvan>> ListeleAsync(string kullaniciId, bool adminMi);
    Task<(EvcilHayvan? Hayvan, IslemSonucu Sonuc)> DetayGetirAsync(int id, string kullaniciId, bool adminMi, bool veterinerMi = false);
    Task<IslemSonucu> EkleAsync(EvcilHayvanFormViewModel model, string sahipId, string? fotografYolu);
    Task<(IslemSonucu Sonuc, string? EskiFotografYolu)> GuncelleAsync(int id, EvcilHayvanFormViewModel model, string kullaniciId, bool adminMi, string? yeniFotografYolu);
    Task<(IslemSonucu Sonuc, string? EskiFotografYolu)> SilAsync(int id, string kullaniciId, bool adminMi);
}
