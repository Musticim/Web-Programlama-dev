using VetKlinik.Services;
using VetKlinik.ViewModels;
using Xunit;

namespace VetKlinik.Tests;

public class VeterinerMusaitlikTests
{
    [Fact]
    public async Task KlinikSaatleriDisiMusaitlikReddedilir()
    {
        using var db = new TestVeritabaniYardimcisi();
        var servis = new VeterinerService(db.Context, null!);

        var erken = await servis.MusaitlikEkleAsync(new MusaitlikEkleViewModel
        {
            VeterinerId = db.VetAyseId,
            Gun = DayOfWeek.Saturday,
            BaslangicSaati = new TimeSpan(8, 0, 0),
            BitisSaati = new TimeSpan(12, 0, 0)
        });

        var gec = await servis.MusaitlikEkleAsync(new MusaitlikEkleViewModel
        {
            VeterinerId = db.VetAyseId,
            Gun = DayOfWeek.Saturday,
            BaslangicSaati = new TimeSpan(14, 0, 0),
            BitisSaati = new TimeSpan(19, 0, 0)
        });

        Assert.False(erken.Basarili);
        Assert.False(gec.Basarili);
    }

    [Fact]
    public async Task AyniGunCakisanMusaitlikReddedilirBitisikKabulEdilir()
    {
        using var db = new TestVeritabaniYardimcisi();
        var servis = new VeterinerService(db.Context, null!);

        // VetAyse Pazartesi 09:00-17:00 musait -> 16:00-18:00 cakisir
        var cakisan = await servis.MusaitlikEkleAsync(new MusaitlikEkleViewModel
        {
            VeterinerId = db.VetAyseId,
            Gun = DayOfWeek.Monday,
            BaslangicSaati = new TimeSpan(16, 0, 0),
            BitisSaati = new TimeSpan(18, 0, 0)
        });

        // 17:00-18:00 klinik saatleri icinde ve bitisik -> kabul edilir
        var gecerli = await servis.MusaitlikEkleAsync(new MusaitlikEkleViewModel
        {
            VeterinerId = db.VetAyseId,
            Gun = DayOfWeek.Monday,
            BaslangicSaati = new TimeSpan(17, 0, 0),
            BitisSaati = new TimeSpan(18, 0, 0)
        });

        Assert.False(cakisan.Basarili);
        Assert.True(gecerli.Basarili);
    }
}
