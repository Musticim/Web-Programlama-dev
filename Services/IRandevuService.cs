using VetKlinik.Models;
using VetKlinik.ViewModels;

namespace VetKlinik.Services;

public interface IRandevuService
{
    Task<(List<UygunSaatSonucViewModel> Sonuclar, IslemSonucu Sonuc)> UygunSaatleriGetirAsync(
        int hizmetId,
        DateOnly tarih,
        int? veterinerId = null,
        int? haricRandevuId = null);

    Task<(Randevu? Randevu, IslemSonucu Sonuc)> OlusturAsync(
        RandevuOlusturViewModel model,
        string kullaniciId,
        bool adminMi);

    Task<(Randevu? Randevu, IslemSonucu Sonuc)> HayvanAdiylaOlusturAsync(
        string hayvanAdi,
        int hizmetId,
        int veterinerId,
        DateTime tarihSaat,
        string kullaniciId,
        bool adminMi);

    Task<List<Randevu>> ListeleAsync(string kullaniciId, bool adminMi, bool veterinerMi);

    Task<(Randevu? Randevu, IslemSonucu Sonuc)> DetayGetirAsync(
        int id,
        string kullaniciId,
        bool adminMi,
        bool veterinerMi);

    Task<IslemSonucu> GuncelleAsync(
        int id,
        RandevuDuzenleViewModel model,
        string kullaniciId,
        bool adminMi);

    Task<IslemSonucu> DurumGuncelleAsync(
        int id,
        RandevuDurumu yeniDurum,
        string kullaniciId,
        bool adminMi,
        bool veterinerMi);

    Task<IslemSonucu> MuayeneNotuKaydetAsync(
        int id,
        string muayeneNotu,
        string kullaniciId,
        bool adminMi,
        bool veterinerMi);

    Task<IslemSonucu> SilAsync(int id, string kullaniciId, bool adminMi);

    Task<List<HizmetCiroRaporuViewModel>> HizmetCiroRaporuGetirAsync();
}
