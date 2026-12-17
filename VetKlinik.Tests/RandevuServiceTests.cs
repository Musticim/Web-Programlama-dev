using VetKlinik.Models;
using VetKlinik.Services;
using VetKlinik.ViewModels;
using Xunit;

namespace VetKlinik.Tests;

public class RandevuServiceTests
{
    [Fact]
    public async Task GecerliRandevuOlusturuldugundaBekliyorVeUcretAnlikKopyalanir()
    {
        using var db = new TestVeritabaniYardimcisi();
        var servis = new RandevuService(db.Context);
        var tarih = TestVeritabaniYardimcisi.SonrakiGun(DayOfWeek.Monday, 10, 0);

        var (randevu, sonuc) = await servis.OlusturAsync(new RandevuOlusturViewModel
        {
            EvcilHayvanId = db.PamukId,
            HizmetId = db.GenelMuayeneId,
            VeterinerId = db.VetAyseId,
            TarihSaat = tarih
        }, "zeynep-1", adminMi: false);

        Assert.True(sonuc.Basarili);
        Assert.NotNull(randevu);
        Assert.Equal(RandevuDurumu.Bekliyor, randevu!.Durum);
        Assert.Equal(30, randevu.SureDakika);
        Assert.Equal(500m, randevu.Ucret);
    }

    [Fact]
    public async Task GecmisTariheRandevuReddedilir()
    {
        using var db = new TestVeritabaniYardimcisi();
        var servis = new RandevuService(db.Context);

        var (_, sonuc) = await servis.OlusturAsync(new RandevuOlusturViewModel
        {
            EvcilHayvanId = db.PamukId,
            HizmetId = db.GenelMuayeneId,
            VeterinerId = db.VetAyseId,
            TarihSaat = DateTime.Now.AddDays(-1)
        }, "zeynep-1", adminMi: false);

        Assert.False(sonuc.Basarili);
    }

    [Fact]
    public async Task VeterinerinVermedigiHizmetReddedilir()
    {
        using var db = new TestVeritabaniYardimcisi();
        var servis = new RandevuService(db.Context);

        var (_, sonuc) = await servis.OlusturAsync(new RandevuOlusturViewModel
        {
            EvcilHayvanId = db.PamukId,
            HizmetId = db.AsiHizmetId,
            VeterinerId = db.VetMehmetId,
            TarihSaat = TestVeritabaniYardimcisi.SonrakiGun(DayOfWeek.Monday, 11, 0)
        }, "zeynep-1", adminMi: false);

        Assert.False(sonuc.Basarili);
    }

    [Fact]
    public async Task MusaitlikDisiGunVeyaSaatReddedilir()
    {
        using var db = new TestVeritabaniYardimcisi();
        var servis = new RandevuService(db.Context);

        var (_, pazarSonuc) = await servis.OlusturAsync(new RandevuOlusturViewModel
        {
            EvcilHayvanId = db.PamukId,
            HizmetId = db.GenelMuayeneId,
            VeterinerId = db.VetAyseId,
            TarihSaat = TestVeritabaniYardimcisi.SonrakiGun(DayOfWeek.Sunday, 11, 0)
        }, "zeynep-1", adminMi: false);

        var (_, gecSaatSonuc) = await servis.OlusturAsync(new RandevuOlusturViewModel
        {
            EvcilHayvanId = db.PamukId,
            HizmetId = db.GenelMuayeneId,
            VeterinerId = db.VetAyseId,
            TarihSaat = TestVeritabaniYardimcisi.SonrakiGun(DayOfWeek.Monday, 16, 45)
        }, "zeynep-1", adminMi: false);

        Assert.False(pazarSonuc.Basarili);
        Assert.False(gecSaatSonuc.Basarili);
    }

    [Fact]
    public async Task VeterinerSaatCakismasiReddedilirVeBitisikSlotKabulEdilir()
    {
        using var db = new TestVeritabaniYardimcisi();
        var servis = new RandevuService(db.Context);
        var bas = TestVeritabaniYardimcisi.SonrakiGun(DayOfWeek.Wednesday, 10, 0);

        var (_, ilk) = await servis.OlusturAsync(new RandevuOlusturViewModel
        {
            EvcilHayvanId = db.PamukId,
            HizmetId = db.DisTemizligiId,
            VeterinerId = db.VetMehmetId,
            TarihSaat = bas
        }, "zeynep-1", adminMi: false);
        Assert.True(ilk.Basarili);

        var (_, cakisan) = await servis.OlusturAsync(new RandevuOlusturViewModel
        {
            EvcilHayvanId = db.ZeytinId,
            HizmetId = db.GenelMuayeneId,
            VeterinerId = db.VetMehmetId,
            TarihSaat = bas.AddMinutes(30)
        }, "emre-1", adminMi: false);
        Assert.False(cakisan.Basarili);

        var (_, bitisik) = await servis.OlusturAsync(new RandevuOlusturViewModel
        {
            EvcilHayvanId = db.ZeytinId,
            HizmetId = db.GenelMuayeneId,
            VeterinerId = db.VetMehmetId,
            TarihSaat = bas.AddMinutes(60)
        }, "emre-1", adminMi: false);
        Assert.True(bitisik.Basarili);
    }

    [Fact]
    public async Task AyniHayvaninFarkliHekimleCakisanRandevusuReddedilir()
    {
        using var db = new TestVeritabaniYardimcisi();
        var servis = new RandevuService(db.Context);
        var tarih = TestVeritabaniYardimcisi.SonrakiGun(DayOfWeek.Friday, 11, 0);

        var (_, ilk) = await servis.OlusturAsync(new RandevuOlusturViewModel
        {
            EvcilHayvanId = db.PamukId,
            HizmetId = db.GenelMuayeneId,
            VeterinerId = db.VetAyseId,
            TarihSaat = tarih
        }, "zeynep-1", adminMi: false);
        Assert.True(ilk.Basarili);

        var (_, ikinci) = await servis.OlusturAsync(new RandevuOlusturViewModel
        {
            EvcilHayvanId = db.PamukId,
            HizmetId = db.GenelMuayeneId,
            VeterinerId = db.VetMehmetId,
            TarihSaat = tarih.AddMinutes(15)
        }, "zeynep-1", adminMi: false);

        Assert.False(ikinci.Basarili);
    }

    [Fact]
    public async Task BaskasininHayvaninaRandevuVeDetayErisimiYetkisizDoner()
    {
        using var db = new TestVeritabaniYardimcisi();
        var servis = new RandevuService(db.Context);
        var tarih = TestVeritabaniYardimcisi.SonrakiGun(DayOfWeek.Tuesday, 14, 0);

        var (randevu, olusturSonuc) = await servis.OlusturAsync(new RandevuOlusturViewModel
        {
            EvcilHayvanId = db.PamukId,
            HizmetId = db.GenelMuayeneId,
            VeterinerId = db.VetAyseId,
            TarihSaat = tarih
        }, "zeynep-1", adminMi: false);
        Assert.True(olusturSonuc.Basarili);

        var (_, baskasiOlustur) = await servis.OlusturAsync(new RandevuOlusturViewModel
        {
            EvcilHayvanId = db.PamukId,
            HizmetId = db.GenelMuayeneId,
            VeterinerId = db.VetAyseId,
            TarihSaat = tarih.AddHours(1)
        }, "emre-1", adminMi: false);
        Assert.True(baskasiOlustur.Yetkisiz);

        var (_, baskasiDetay) = await servis.DetayGetirAsync(randevu!.Id, "emre-1", adminMi: false, veterinerMi: false);
        Assert.True(baskasiDetay.Yetkisiz);
    }

    [Fact]
    public async Task UygunSaatlerDoluSlotuGizlerHaricIdIleGosterir()
    {
        using var db = new TestVeritabaniYardimcisi();
        var servis = new RandevuService(db.Context);
        var tarih = TestVeritabaniYardimcisi.SonrakiGun(DayOfWeek.Thursday, 11, 0);

        var (randevu, _) = await servis.OlusturAsync(new RandevuOlusturViewModel
        {
            EvcilHayvanId = db.PamukId,
            HizmetId = db.GenelMuayeneId,
            VeterinerId = db.VetAyseId,
            TarihSaat = tarih
        }, "zeynep-1", adminMi: false);

        var gun = DateOnly.FromDateTime(tarih);
        var (haricYok, _) = await servis.UygunSaatleriGetirAsync(db.GenelMuayeneId, gun, db.VetAyseId);
        Assert.DoesNotContain("11:00", haricYok.Single().BosSaatler);

        var (haricVar, _) = await servis.UygunSaatleriGetirAsync(db.GenelMuayeneId, gun, db.VetAyseId, randevu!.Id);
        Assert.Contains("11:00", haricVar.Single().BosSaatler);
    }

    [Fact]
    public async Task DurumGecisleriVeGecmisIptalKontroluCalisir()
    {
        using var db = new TestVeritabaniYardimcisi();
        var servis = new RandevuService(db.Context);
        var tarih = TestVeritabaniYardimcisi.SonrakiGun(DayOfWeek.Monday, 13, 0);

        var (randevu, _) = await servis.OlusturAsync(new RandevuOlusturViewModel
        {
            EvcilHayvanId = db.PamukId,
            HizmetId = db.GenelMuayeneId,
            VeterinerId = db.VetAyseId,
            TarihSaat = tarih
        }, "zeynep-1", adminMi: false);

        var uyeOnay = await servis.DurumGuncelleAsync(randevu!.Id, RandevuDurumu.Onaylandi, "zeynep-1", false, false);
        Assert.True(uyeOnay.Yetkisiz);

        var vetOnay = await servis.DurumGuncelleAsync(randevu.Id, RandevuDurumu.Onaylandi, "vet-ayse-1", false, true);
        Assert.True(vetOnay.Basarili);

        var notSonuc = await servis.MuayeneNotuKaydetAsync(randevu.Id, "Genel durum iyi.", "vet-ayse-1", false, true);
        Assert.True(notSonuc.Basarili);

        var (guncel, _) = await servis.DetayGetirAsync(randevu.Id, "zeynep-1", false, false);
        Assert.Equal(RandevuDurumu.Tamamlandi, guncel!.Durum);

        var gecmis = new Randevu
        {
            EvcilHayvanId = db.PamukId,
            HizmetId = db.GenelMuayeneId,
            VeterinerId = db.VetAyseId,
            TarihSaat = DateTime.Now.AddDays(-2),
            SureDakika = 30,
            Ucret = 500,
            Durum = RandevuDurumu.Onaylandi,
            OlusturulmaTarihi = DateTime.Now.AddDays(-3)
        };
        db.Context.Randevular.Add(gecmis);
        await db.Context.SaveChangesAsync();

        var gecmisIptal = await servis.DurumGuncelleAsync(gecmis.Id, RandevuDurumu.IptalEdildi, "zeynep-1", false, false);
        Assert.False(gecmisIptal.Basarili);
    }

    [Fact]
    public async Task CiroRaporuYalnizcaOnayliVeTamamlananlariHesaplar()
    {
        using var db = new TestVeritabaniYardimcisi();
        var servis = new RandevuService(db.Context);

        db.Context.Randevular.AddRange(
            new Randevu { EvcilHayvanId = db.PamukId, HizmetId = db.GenelMuayeneId, VeterinerId = db.VetAyseId, TarihSaat = DateTime.Today.AddDays(-1).AddHours(10), SureDakika = 30, Ucret = 500, Durum = RandevuDurumu.Tamamlandi },
            new Randevu { EvcilHayvanId = db.PamukId, HizmetId = db.GenelMuayeneId, VeterinerId = db.VetAyseId, TarihSaat = DateTime.Today.AddDays(2).AddHours(11), SureDakika = 30, Ucret = 500, Durum = RandevuDurumu.Onaylandi },
            new Randevu { EvcilHayvanId = db.ZeytinId, HizmetId = db.GenelMuayeneId, VeterinerId = db.VetAyseId, TarihSaat = DateTime.Today.AddDays(2).AddHours(12), SureDakika = 30, Ucret = 500, Durum = RandevuDurumu.Bekliyor },
            new Randevu { EvcilHayvanId = db.ZeytinId, HizmetId = db.DisTemizligiId, VeterinerId = db.VetMehmetId, TarihSaat = DateTime.Today.AddDays(2).AddHours(14), SureDakika = 60, Ucret = 1500, Durum = RandevuDurumu.IptalEdildi }
        );
        await db.Context.SaveChangesAsync();

        var rapor = await servis.HizmetCiroRaporuGetirAsync();
        Assert.Single(rapor);
        Assert.Equal(2, rapor[0].RandevuSayisi);
        Assert.Equal(1000m, rapor[0].ToplamCiro);
    }

    [Fact]
    public async Task MuayeneNotu1000KarakteriAsarsaReddedilir()
    {
        using var db = new TestVeritabaniYardimcisi();
        var servis = new RandevuService(db.Context);
        var tarih = TestVeritabaniYardimcisi.SonrakiGun(DayOfWeek.Monday, 10, 0);

        var (randevu, _) = await servis.OlusturAsync(new RandevuOlusturViewModel
        {
            EvcilHayvanId = db.PamukId,
            HizmetId = db.GenelMuayeneId,
            VeterinerId = db.VetAyseId,
            TarihSaat = tarih
        }, "zeynep-1", adminMi: false);

        await servis.DurumGuncelleAsync(randevu!.Id, RandevuDurumu.Onaylandi, "vet-ayse-1", false, true);

        var uzunNot = new string('a', 1001);
        var sonuc = await servis.MuayeneNotuKaydetAsync(randevu.Id, uzunNot, "vet-ayse-1", false, true);
        Assert.False(sonuc.Basarili);
    }
}
