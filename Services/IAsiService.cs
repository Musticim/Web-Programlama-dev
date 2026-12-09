using VetKlinik.Models;
using VetKlinik.ViewModels;

namespace VetKlinik.Services;

public interface IAsiService
{
    Task<(EvcilHayvan? Hayvan, List<AsiKaydi> Asilar, IslemSonucu Sonuc)> HayvaninAsilariniGetirAsync(int evcilHayvanId, string kullaniciId, bool adminMi);
    Task<(EvcilHayvan? Hayvan, List<AsiKaydi> Asilar, IslemSonucu Sonuc)> HayvanAdiylaAsiTakvimiGetirAsync(string hayvanAdi, string kullaniciId, bool adminMi);
    Task<(AsiKaydi? Asi, IslemSonucu Sonuc)> IdIleGetirAsync(int id, string kullaniciId, bool adminMi);
    Task<IslemSonucu> EkleAsync(AsiFormViewModel model, string kullaniciId, bool adminMi, bool veterinerMi = false);
    Task<(IslemSonucu Sonuc, int? EvcilHayvanId)> GuncelleAsync(int id, AsiFormViewModel model, string kullaniciId, bool adminMi);
    Task<(IslemSonucu Sonuc, int? EvcilHayvanId)> SilAsync(int id, string kullaniciId, bool adminMi);
}
