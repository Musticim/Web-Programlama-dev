using VetKlinik.Models;
using VetKlinik.Services;
using VetKlinik.ViewModels;
using Xunit;

namespace VetKlinik.Tests;

public class AsiServiceTests
{
    [Fact]
    public async Task SahipGecerliAsiEklerTersTarihReddedilir()
    {
        using var db = new TestVeritabaniYardimcisi();
        var servis = new AsiService(db.Context);
        var bugun = DateOnly.FromDateTime(DateTime.Today);

        var ok = await servis.EkleAsync(new AsiFormViewModel
        {
            EvcilHayvanId = db.PamukId,
            AsiAdi = "Kuduz",
            YapildigiTarih = bugun.AddDays(-5),
            SonrakiDozTarihi = bugun.AddDays(10)
        }, "zeynep-1", adminMi: false);
        Assert.True(ok.Basarili);

        var hata = await servis.EkleAsync(new AsiFormViewModel
        {
            EvcilHayvanId = db.PamukId,
            AsiAdi = "Karma",
            YapildigiTarih = bugun,
            SonrakiDozTarihi = bugun.AddDays(-1)
        }, "zeynep-1", adminMi: false);
        Assert.False(hata.Basarili);
    }

    [Fact]
    public async Task BaskasininHayvaninaAsiIslemleriYetkisizDoner()
    {
        using var db = new TestVeritabaniYardimcisi();
        var servis = new AsiService(db.Context);
        var bugun = DateOnly.FromDateTime(DateTime.Today);

        await servis.EkleAsync(new AsiFormViewModel
        {
            EvcilHayvanId = db.PamukId,
            AsiAdi = "Karma",
            YapildigiTarih = bugun
        }, "zeynep-1", adminMi: false);

        var asiId = db.Context.AsiKayitlari.Single().Id;

        var (_, _, getir) = await servis.HayvaninAsilariniGetirAsync(db.PamukId, "emre-1", false);
        var ekle = await servis.EkleAsync(new AsiFormViewModel { EvcilHayvanId = db.PamukId, AsiAdi = "Test", YapildigiTarih = bugun }, "emre-1", false);
        var (guncelle, _) = await servis.GuncelleAsync(asiId, new AsiFormViewModel { EvcilHayvanId = db.PamukId, AsiAdi = "Test", YapildigiTarih = bugun }, "emre-1", false);
        var (sil, _) = await servis.SilAsync(asiId, "emre-1", false);

        Assert.True(getir.Yetkisiz);
        Assert.True(ekle.Yetkisiz);
        Assert.True(guncelle.Yetkisiz);
        Assert.True(sil.Yetkisiz);
    }

    [Fact]
    public async Task RandevuluVeterinerAsiEkleyebilirBaskaVeterinerEngellenir()
    {
        using var db = new TestVeritabaniYardimcisi();
        db.Context.Randevular.Add(new Randevu
        {
            EvcilHayvanId = db.PamukId,
            HizmetId = db.GenelMuayeneId,
            VeterinerId = db.VetAyseId,
            TarihSaat = DateTime.Today.AddDays(1).AddHours(10),
            SureDakika = 30,
            Ucret = 500,
            Durum = RandevuDurumu.Onaylandi
        });
        await db.Context.SaveChangesAsync();

        var servis = new AsiService(db.Context);
        var bugun = DateOnly.FromDateTime(DateTime.Today);

        var ayseSonuc = await servis.EkleAsync(new AsiFormViewModel
        {
            EvcilHayvanId = db.PamukId,
            AsiAdi = "Lösemi",
            YapildigiTarih = bugun
        }, "vet-ayse-1", adminMi: false, veterinerMi: true);

        var mehmetSonuc = await servis.EkleAsync(new AsiFormViewModel
        {
            EvcilHayvanId = db.PamukId,
            AsiAdi = "Parazit",
            YapildigiTarih = bugun
        }, "vet-mehmet-1", adminMi: false, veterinerMi: true);

        Assert.True(ayseSonuc.Basarili);
        Assert.True(mehmetSonuc.Yetkisiz);
    }

    [Fact]
    public async Task HayvanAdiylaAsiTakvimiKullaniciyaGoreIzoleCalisir()
    {
        using var db = new TestVeritabaniYardimcisi();
        var servis = new AsiService(db.Context);

        var (hayvan, _, ok) = await servis.HayvanAdiylaAsiTakvimiGetirAsync("pamuk", "zeynep-1", adminMi: false);
        var (_, _, diger) = await servis.HayvanAdiylaAsiTakvimiGetirAsync("Zeytin", "zeynep-1", adminMi: false);

        Assert.True(ok.Basarili);
        Assert.Equal(db.PamukId, hayvan!.Id);
        Assert.True(diger.Bulunamadi);
    }
}
