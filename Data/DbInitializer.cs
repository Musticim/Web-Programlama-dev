using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Models;

namespace VetKlinik.Data;

public static class DbInitializer
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        var context = services.GetRequiredService<VetKlinikContext>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();

        // Veritabanı yoksa migration'ları uygula, rolleri ve başlangıç verilerini oluştur
        await context.Database.MigrateAsync();

        string[] roller = { Roller.Admin, Roller.Veteriner, Roller.Uye };
        foreach (var rol in roller)
        {
            if (!await roleManager.RoleExistsAsync(rol))
            {
                await roleManager.CreateAsync(new IdentityRole(rol));
            }
        }

        // Ödevde istenen admin hesabı (b251210371@sakarya.edu.tr / sau)
        await KullaniciOlusturAsync(
            userManager,
            "b251210371@sakarya.edu.tr",
            "Sistem Yöneticisi",
            "sau",
            Roller.Admin);

        if (!await context.Klinikler.AnyAsync())
        {
            var klinik = new Klinik
            {
                Ad = "Sakarya VetKlinik",
                Adres = "Serdivan / Sakarya",
                Telefon = "0264 000 00 00",
                AcilisSaati = new TimeSpan(9, 0, 0),
                KapanisSaati = new TimeSpan(18, 0, 0)
            };
            context.Klinikler.Add(klinik);
            await context.SaveChangesAsync();

            var genelMuayene = new Hizmet { Ad = "Genel Muayene", Aciklama = "Kapsamlı fiziksel muayene ve sağlık değerlendirmesi.", SureDakika = 30, Ucret = 500, KlinikId = klinik.Id };
            var asiUygulamasi = new Hizmet { Ad = "Aşı Uygulaması", Aciklama = "Düzenli koruyucu aşı uygulaması ve takip kaydı.", SureDakika = 20, Ucret = 350, KlinikId = klinik.Id };
            var kisirlastirma = new Hizmet { Ad = "Kısırlaştırma", Aciklama = "Operasyon öncesi kontrol dahil cerrahi işlem.", SureDakika = 120, Ucret = 3000, KlinikId = klinik.Id };
            var disTemizligi = new Hizmet { Ad = "Diş Taşı Temizliği", Aciklama = "Ultrasonik diş taşı temizliği ve ağız bakımı.", SureDakika = 60, Ucret = 1500, KlinikId = klinik.Id };
            var kanTahlili = new Hizmet { Ad = "Kan Tahlili", Aciklama = "Hemogram ve temel biyokimya laboratuvar analizi.", SureDakika = 30, Ucret = 800, KlinikId = klinik.Id };

            context.Hizmetler.AddRange(genelMuayene, asiUygulamasi, kisirlastirma, disTemizligi, kanTahlili);
            await context.SaveChangesAsync();

            var ayseUser = await KullaniciOlusturAsync(userManager, "ayse.yilmaz@vetklinik.com", "Dr. Ayşe Yılmaz", "123", Roller.Veteriner, "0532 200 10 10");
            var mehmetUser = await KullaniciOlusturAsync(userManager, "mehmet.kaya@vetklinik.com", "Dr. Mehmet Kaya", "123", Roller.Veteriner, "0532 200 20 20");
            var selinUser = await KullaniciOlusturAsync(userManager, "selin.arslan@vetklinik.com", "Dr. Selin Arslan", "123", Roller.Veteriner, "0532 200 30 30");

            var vetAyse = new Veteriner
            {
                AdSoyad = "Dr. Ayşe Yılmaz",
                UzmanlikAlani = "Dahiliye ve Aşılama",
                Telefon = "0532 200 10 10",
                Email = ayseUser.Email,
                KullaniciId = ayseUser.Id,
                KlinikId = klinik.Id
            };

            var vetMehmet = new Veteriner
            {
                AdSoyad = "Dr. Mehmet Kaya",
                UzmanlikAlani = "Cerrahi ve Diş",
                Telefon = "0532 200 20 20",
                Email = mehmetUser.Email,
                KullaniciId = mehmetUser.Id,
                KlinikId = klinik.Id
            };

            var vetSelin = new Veteriner
            {
                AdSoyad = "Dr. Selin Arslan",
                UzmanlikAlani = "Egzotik Hayvan ve Dermatoloji",
                Telefon = "0532 200 30 30",
                Email = selinUser.Email,
                KullaniciId = selinUser.Id,
                KlinikId = klinik.Id
            };

            context.Veterinerler.AddRange(vetAyse, vetMehmet, vetSelin);
            await context.SaveChangesAsync();

            context.VeterinerHizmetler.AddRange(
                new VeterinerHizmet { VeterinerId = vetAyse.Id, HizmetId = genelMuayene.Id },
                new VeterinerHizmet { VeterinerId = vetAyse.Id, HizmetId = asiUygulamasi.Id },
                new VeterinerHizmet { VeterinerId = vetAyse.Id, HizmetId = kanTahlili.Id },
                new VeterinerHizmet { VeterinerId = vetMehmet.Id, HizmetId = genelMuayene.Id },
                new VeterinerHizmet { VeterinerId = vetMehmet.Id, HizmetId = kisirlastirma.Id },
                new VeterinerHizmet { VeterinerId = vetMehmet.Id, HizmetId = disTemizligi.Id },
                new VeterinerHizmet { VeterinerId = vetSelin.Id, HizmetId = genelMuayene.Id },
                new VeterinerHizmet { VeterinerId = vetSelin.Id, HizmetId = asiUygulamasi.Id }
            );

            foreach (var gun in new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday })
            {
                context.VeterinerMusaitlikler.Add(new VeterinerMusaitlik
                {
                    VeterinerId = vetAyse.Id,
                    Gun = gun,
                    BaslangicSaati = new TimeSpan(9, 0, 0),
                    BitisSaati = new TimeSpan(17, 0, 0)
                });
            }

            foreach (var gun in new[] { DayOfWeek.Monday, DayOfWeek.Wednesday, DayOfWeek.Friday })
            {
                context.VeterinerMusaitlikler.Add(new VeterinerMusaitlik
                {
                    VeterinerId = vetMehmet.Id,
                    Gun = gun,
                    BaslangicSaati = new TimeSpan(10, 0, 0),
                    BitisSaati = new TimeSpan(18, 0, 0)
                });
            }
            context.VeterinerMusaitlikler.Add(new VeterinerMusaitlik
            {
                VeterinerId = vetMehmet.Id,
                Gun = DayOfWeek.Saturday,
                BaslangicSaati = new TimeSpan(10, 0, 0),
                BitisSaati = new TimeSpan(14, 0, 0)
            });

            foreach (var gun in new[] { DayOfWeek.Tuesday, DayOfWeek.Thursday })
            {
                context.VeterinerMusaitlikler.Add(new VeterinerMusaitlik
                {
                    VeterinerId = vetSelin.Id,
                    Gun = gun,
                    BaslangicSaati = new TimeSpan(9, 0, 0),
                    BitisSaati = new TimeSpan(17, 0, 0)
                });
            }
            context.VeterinerMusaitlikler.Add(new VeterinerMusaitlik
            {
                VeterinerId = vetSelin.Id,
                Gun = DayOfWeek.Saturday,
                BaslangicSaati = new TimeSpan(10, 0, 0),
                BitisSaati = new TimeSpan(15, 0, 0)
            });

            await context.SaveChangesAsync();
        }

        if (!await context.EvcilHayvanlar.AnyAsync())
        {
            var zeynep = await KullaniciOlusturAsync(userManager, "zeynep.demir@vetklinik.com", "Zeynep Demir", "123", Roller.Uye, "0532 111 22 33");
            var emre = await KullaniciOlusturAsync(userManager, "emre.celik@vetklinik.com", "Emre Çelik", "123", Roller.Uye, "0533 444 55 66");

            var bugun = DateOnly.FromDateTime(DateTime.Today);

            var pamuk = new EvcilHayvan
            {
                Ad = "Pamuk",
                Tur = "Kedi",
                Irk = "Van Kedisi",
                DogumTarihi = bugun.AddYears(-2).AddMonths(-3),
                Kilo = 4.2,
                FotografYolu = "/images/hayvanlar/pamuk.jpg",
                SahipId = zeynep.Id
            };
            var tarcin = new EvcilHayvan
            {
                Ad = "Tarçın",
                Tur = "Köpek",
                Irk = "Golden Retriever",
                DogumTarihi = bugun.AddYears(-3).AddMonths(-1),
                Kilo = 26.5,
                FotografYolu = "/images/hayvanlar/tarcin.jpg",
                SahipId = zeynep.Id
            };
            var mavis = new EvcilHayvan
            {
                Ad = "Maviş",
                Tur = "Kuş",
                Irk = "Muhabbet Kuşu",
                DogumTarihi = bugun.AddYears(-1),
                Kilo = 0.1,
                FotografYolu = "/images/hayvanlar/mavis.jpg",
                SahipId = emre.Id
            };
            var zeytin = new EvcilHayvan
            {
                Ad = "Zeytin",
                Tur = "Kedi",
                Irk = "British Shorthair",
                DogumTarihi = bugun.AddYears(-4),
                Kilo = 5.1,
                FotografYolu = "/images/hayvanlar/zeytin.jpg",
                SahipId = emre.Id
            };

            context.EvcilHayvanlar.AddRange(pamuk, tarcin, mavis, zeytin);
            await context.SaveChangesAsync();

            context.AsiKayitlari.AddRange(
                new AsiKaydi
                {
                    EvcilHayvanId = pamuk.Id,
                    AsiAdi = "Kuduz Aşısı",
                    YapildigiTarih = bugun.AddMonths(-11),
                    SonrakiDozTarihi = bugun.AddDays(20),
                    Notlar = "Yıllık tekrar dozu yaklaşıyor."
                },
                new AsiKaydi
                {
                    EvcilHayvanId = pamuk.Id,
                    AsiAdi = "Karma Aşı",
                    YapildigiTarih = bugun.AddMonths(-2),
                    SonrakiDozTarihi = bugun.AddMonths(10),
                    Notlar = "Sorunsuz uygulandı."
                },
                new AsiKaydi
                {
                    EvcilHayvanId = tarcin.Id,
                    AsiAdi = "Kuduz Aşısı",
                    YapildigiTarih = bugun.AddMonths(-4),
                    SonrakiDozTarihi = bugun.AddMonths(8),
                    Notlar = "Pasaport işlendi."
                },
                new AsiKaydi
                {
                    EvcilHayvanId = tarcin.Id,
                    AsiAdi = "Bronşin Aşısı",
                    YapildigiTarih = bugun.AddMonths(-6),
                    SonrakiDozTarihi = bugun.AddMonths(6)
                },
                new AsiKaydi
                {
                    EvcilHayvanId = mavis.Id,
                    AsiAdi = "İç / Dış Parazit",
                    YapildigiTarih = bugun.AddMonths(-3),
                    SonrakiDozTarihi = bugun.AddDays(12),
                    Notlar = "Genel kanatlı bakımı yapıldı."
                },
                new AsiKaydi
                {
                    EvcilHayvanId = zeytin.Id,
                    AsiAdi = "Karma Aşı",
                    YapildigiTarih = bugun.AddYears(-1).AddDays(-10),
                    SonrakiDozTarihi = bugun.AddDays(-10),
                    Notlar = "Tekrar dozu gecikmiş durumda."
                },
                new AsiKaydi
                {
                    EvcilHayvanId = zeytin.Id,
                    AsiAdi = "Lösemi Aşısı",
                    YapildigiTarih = bugun.AddMonths(-5),
                    SonrakiDozTarihi = bugun.AddMonths(7)
                }
            );
            await context.SaveChangesAsync();

            if (!await context.Randevular.AnyAsync())
            {
                var muayene = await context.Hizmetler.FirstOrDefaultAsync(h => h.Ad == "Genel Muayene");
                var disTemizligi = await context.Hizmetler.FirstOrDefaultAsync(h => h.Ad == "Diş Taşı Temizliği");
                var vetAyse = await context.Veterinerler.FirstOrDefaultAsync(v => v.Email == "ayse.yilmaz@vetklinik.com");
                var vetMehmet = await context.Veterinerler.FirstOrDefaultAsync(v => v.Email == "mehmet.kaya@vetklinik.com");
                var vetSelin = await context.Veterinerler.FirstOrDefaultAsync(v => v.Email == "selin.arslan@vetklinik.com");

                if (muayene != null && disTemizligi != null && vetAyse != null && vetMehmet != null && vetSelin != null)
                {
                    var pzt = DateTime.Today.AddDays(1);
                    while (pzt.DayOfWeek != DayOfWeek.Monday)
                        pzt = pzt.AddDays(1);
                    var sali = pzt.AddDays(1);

                    context.Randevular.AddRange(
                        new Randevu
                        {
                            EvcilHayvanId = pamuk.Id,
                            HizmetId = muayene.Id,
                            VeterinerId = vetAyse.Id,
                            TarihSaat = DateTime.Today.AddDays(-5).AddHours(10),
                            SureDakika = muayene.SureDakika,
                            Ucret = muayene.Ucret,
                            Durum = RandevuDurumu.Tamamlandi,
                            MuayeneNotu = "Genel sağlık durumu gayet iyi, kilo takibi ve yaklaşan kuduz aşısı hatırlatıldı.",
                            OlusturulmaTarihi = DateTime.Now.AddDays(-7)
                        },
                        new Randevu
                        {
                            EvcilHayvanId = tarcin.Id,
                            HizmetId = disTemizligi.Id,
                            VeterinerId = vetMehmet.Id,
                            TarihSaat = pzt.AddHours(10),
                            SureDakika = disTemizligi.SureDakika,
                            Ucret = disTemizligi.Ucret,
                            Durum = RandevuDurumu.Onaylandi,
                            OlusturulmaTarihi = DateTime.Now.AddDays(-1)
                        },
                        new Randevu
                        {
                            EvcilHayvanId = zeytin.Id,
                            HizmetId = muayene.Id,
                            VeterinerId = vetAyse.Id,
                            TarihSaat = pzt.AddHours(11),
                            SureDakika = muayene.SureDakika,
                            Ucret = muayene.Ucret,
                            Durum = RandevuDurumu.Bekliyor,
                            OlusturulmaTarihi = DateTime.Now
                        },
                        new Randevu
                        {
                            EvcilHayvanId = mavis.Id,
                            HizmetId = muayene.Id,
                            VeterinerId = vetSelin.Id,
                            TarihSaat = sali.AddHours(10),
                            SureDakika = muayene.SureDakika,
                            Ucret = muayene.Ucret,
                            Durum = RandevuDurumu.Bekliyor,
                            OlusturulmaTarihi = DateTime.Now
                        }
                    );
                    await context.SaveChangesAsync();
                }
            }
        }
    }

    private static async Task<ApplicationUser> KullaniciOlusturAsync(
        UserManager<ApplicationUser> userManager,
        string email,
        string adSoyad,
        string sifre,
        string rol,
        string? telefon = null)
    {
        var mevcut = await userManager.FindByEmailAsync(email);
        if (mevcut != null)
        {
            if (!await userManager.IsInRoleAsync(mevcut, rol))
            {
                await userManager.AddToRoleAsync(mevcut, rol);
            }
            return mevcut;
        }

        var kullanici = new ApplicationUser
        {
            UserName = email,
            Email = email,
            AdSoyad = adSoyad,
            PhoneNumber = telefon,
            EmailConfirmed = true
        };

        var sonuc = await userManager.CreateAsync(kullanici, sifre);
        if (!sonuc.Succeeded)
        {
            var hatalar = string.Join("; ", sonuc.Errors.Select(e => e.Description));
            throw new Exception($"{email} kullanıcısı oluşturulamadı: {hatalar}");
        }

        await userManager.AddToRoleAsync(kullanici, rol);
        return kullanici;
    }
}
