using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Tests;

public sealed class TestVeritabaniYardimcisi : IDisposable
{
    private readonly SqliteConnection _baglanti;
    public VetKlinikContext Context { get; }

    public int KlinikId { get; }
    public int GenelMuayeneId { get; }
    public int DisTemizligiId { get; }
    public int AsiHizmetId { get; }
    public int VetAyseId { get; }
    public int VetMehmetId { get; }
    public int PamukId { get; }
    public int ZeytinId { get; }

    public TestVeritabaniYardimcisi()
    {
        _baglanti = new SqliteConnection("Data Source=:memory:");
        _baglanti.Open();

        var options = new DbContextOptionsBuilder<VetKlinikContext>()
            .UseSqlite(_baglanti)
            .Options;

        Context = new VetKlinikContext(options);
        Context.Database.EnsureCreated();

        var admin = new ApplicationUser { Id = "admin-1", UserName = "admin@test.local", Email = "admin@test.local", AdSoyad = "Admin" };
        var zeynep = new ApplicationUser { Id = "zeynep-1", UserName = "zeynep@test.local", Email = "zeynep@test.local", AdSoyad = "Zeynep Demir" };
        var emre = new ApplicationUser { Id = "emre-1", UserName = "emre@test.local", Email = "emre@test.local", AdSoyad = "Emre Çelik" };
        var ayseUser = new ApplicationUser { Id = "vet-ayse-1", UserName = "ayse@test.local", Email = "ayse@test.local", AdSoyad = "Dr. Ayşe Yılmaz" };
        var mehmetUser = new ApplicationUser { Id = "vet-mehmet-1", UserName = "mehmet@test.local", Email = "mehmet@test.local", AdSoyad = "Dr. Mehmet Kaya" };
        Context.Users.AddRange(admin, zeynep, emre, ayseUser, mehmetUser);

        var klinik = new Klinik
        {
            Ad = "Test Klinik",
            Adres = "Serdivan / Sakarya",
            Telefon = "0264 000 00 00",
            AcilisSaati = new TimeSpan(9, 0, 0),
            KapanisSaati = new TimeSpan(18, 0, 0)
        };
        Context.Klinikler.Add(klinik);
        Context.SaveChanges();
        KlinikId = klinik.Id;

        var genelMuayene = new Hizmet { Ad = "Genel Muayene", SureDakika = 30, Ucret = 500, KlinikId = klinik.Id };
        var disTemizligi = new Hizmet { Ad = "Diş Taşı Temizliği", SureDakika = 60, Ucret = 1500, KlinikId = klinik.Id };
        var asi = new Hizmet { Ad = "Aşı Uygulaması", SureDakika = 20, Ucret = 350, KlinikId = klinik.Id };
        Context.Hizmetler.AddRange(genelMuayene, disTemizligi, asi);
        Context.SaveChanges();

        GenelMuayeneId = genelMuayene.Id;
        DisTemizligiId = disTemizligi.Id;
        AsiHizmetId = asi.Id;

        var vetAyse = new Veteriner
        {
            AdSoyad = "Dr. Ayşe Yılmaz",
            UzmanlikAlani = "Dahiliye",
            Email = "ayse@test.local",
            KullaniciId = ayseUser.Id,
            KlinikId = klinik.Id
        };
        var vetMehmet = new Veteriner
        {
            AdSoyad = "Dr. Mehmet Kaya",
            UzmanlikAlani = "Cerrahi",
            Email = "mehmet@test.local",
            KullaniciId = mehmetUser.Id,
            KlinikId = klinik.Id
        };
        Context.Veterinerler.AddRange(vetAyse, vetMehmet);
        Context.SaveChanges();

        VetAyseId = vetAyse.Id;
        VetMehmetId = vetMehmet.Id;

        Context.VeterinerHizmetler.AddRange(
            new VeterinerHizmet { VeterinerId = vetAyse.Id, HizmetId = genelMuayene.Id },
            new VeterinerHizmet { VeterinerId = vetAyse.Id, HizmetId = asi.Id },
            new VeterinerHizmet { VeterinerId = vetMehmet.Id, HizmetId = genelMuayene.Id },
            new VeterinerHizmet { VeterinerId = vetMehmet.Id, HizmetId = disTemizligi.Id }
        );

        foreach (var gun in new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday })
        {
            Context.VeterinerMusaitlikler.Add(new VeterinerMusaitlik
            {
                VeterinerId = vetAyse.Id,
                Gun = gun,
                BaslangicSaati = new TimeSpan(9, 0, 0),
                BitisSaati = new TimeSpan(17, 0, 0)
            });
        }

        foreach (var gun in new[] { DayOfWeek.Monday, DayOfWeek.Wednesday, DayOfWeek.Friday })
        {
            Context.VeterinerMusaitlikler.Add(new VeterinerMusaitlik
            {
                VeterinerId = vetMehmet.Id,
                Gun = gun,
                BaslangicSaati = new TimeSpan(10, 0, 0),
                BitisSaati = new TimeSpan(18, 0, 0)
            });
        }

        var pamuk = new EvcilHayvan
        {
            Ad = "Pamuk",
            Tur = "Kedi",
            Irk = "Van Kedisi",
            DogumTarihi = DateOnly.FromDateTime(DateTime.Today.AddYears(-2)),
            Kilo = 4.2,
            SahipId = zeynep.Id
        };
        var zeytin = new EvcilHayvan
        {
            Ad = "Zeytin",
            Tur = "Kedi",
            Irk = "Tekir",
            DogumTarihi = DateOnly.FromDateTime(DateTime.Today.AddYears(-1)),
            Kilo = 3.5,
            SahipId = emre.Id
        };
        Context.EvcilHayvanlar.AddRange(pamuk, zeytin);
        Context.SaveChanges();

        PamukId = pamuk.Id;
        ZeytinId = zeytin.Id;
    }

    public static DateTime SonrakiGun(DayOfWeek gun, int saat, int dakika = 0)
    {
        var d = DateTime.Today.AddDays(1);
        while (d.DayOfWeek != gun)
        {
            d = d.AddDays(1);
        }
        return d.AddHours(saat).AddMinutes(dakika);
    }

    public void Dispose()
    {
        Context.Dispose();
        _baglanti.Dispose();
    }
}
