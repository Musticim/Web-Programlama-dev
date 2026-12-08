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

        await context.Database.MigrateAsync();

        string[] roller = { Roller.Admin, Roller.Veteriner, Roller.Uye };
        foreach (var rol in roller)
        {
            if (!await roleManager.RoleExistsAsync(rol))
            {
                await roleManager.CreateAsync(new IdentityRole(rol));
            }
        }

        // Ödevde istenen sabit admin hesabı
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

            var genelMuayene = new Hizmet { Ad = "Genel Muayene", SureDakika = 30, Ucret = 500, KlinikId = klinik.Id };
            var asiUygulamasi = new Hizmet { Ad = "Aşı Uygulaması", SureDakika = 20, Ucret = 350, KlinikId = klinik.Id };
            var kisirlastirma = new Hizmet { Ad = "Kısırlaştırma", SureDakika = 120, Ucret = 3000, KlinikId = klinik.Id };
            var disTemizligi = new Hizmet { Ad = "Diş Taşı Temizliği", SureDakika = 60, Ucret = 1500, KlinikId = klinik.Id };
            var kanTahlili = new Hizmet { Ad = "Kan Tahlili", SureDakika = 30, Ucret = 800, KlinikId = klinik.Id };

            context.Hizmetler.AddRange(genelMuayene, asiUygulamasi, kisirlastirma, disTemizligi, kanTahlili);
            await context.SaveChangesAsync();

            var ayseUser = await KullaniciOlusturAsync(
                userManager,
                "ayse.yilmaz@vetklinik.com",
                "Dr. Ayşe Yılmaz",
                "123",
                Roller.Veteriner);

            var mehmetUser = await KullaniciOlusturAsync(
                userManager,
                "mehmet.kaya@vetklinik.com",
                "Dr. Mehmet Kaya",
                "123",
                Roller.Veteriner);

            var vetAyse = new Veteriner
            {
                AdSoyad = "Dr. Ayşe Yılmaz",
                UzmanlikAlani = "Dahiliye ve Aşılama",
                Email = ayseUser.Email,
                KullaniciId = ayseUser.Id,
                KlinikId = klinik.Id
            };

            var vetMehmet = new Veteriner
            {
                AdSoyad = "Dr. Mehmet Kaya",
                UzmanlikAlani = "Cerrahi ve Diş",
                Email = mehmetUser.Email,
                KullaniciId = mehmetUser.Id,
                KlinikId = klinik.Id
            };

            context.Veterinerler.AddRange(vetAyse, vetMehmet);
            await context.SaveChangesAsync();

            context.VeterinerHizmetler.AddRange(
                new VeterinerHizmet { VeterinerId = vetAyse.Id, HizmetId = genelMuayene.Id },
                new VeterinerHizmet { VeterinerId = vetAyse.Id, HizmetId = asiUygulamasi.Id },
                new VeterinerHizmet { VeterinerId = vetAyse.Id, HizmetId = kanTahlili.Id },
                new VeterinerHizmet { VeterinerId = vetMehmet.Id, HizmetId = genelMuayene.Id },
                new VeterinerHizmet { VeterinerId = vetMehmet.Id, HizmetId = kisirlastirma.Id },
                new VeterinerHizmet { VeterinerId = vetMehmet.Id, HizmetId = disTemizligi.Id }
            );

            DayOfWeek[] haftaIci =
            {
                DayOfWeek.Monday,
                DayOfWeek.Tuesday,
                DayOfWeek.Wednesday,
                DayOfWeek.Thursday,
                DayOfWeek.Friday
            };
            foreach (var gun in haftaIci)
            {
                context.VeterinerMusaitlikler.Add(new VeterinerMusaitlik
                {
                    VeterinerId = vetAyse.Id,
                    Gun = gun,
                    BaslangicSaati = new TimeSpan(9, 0, 0),
                    BitisSaati = new TimeSpan(17, 0, 0)
                });
            }

            DayOfWeek[] mehmetGunler = { DayOfWeek.Monday, DayOfWeek.Wednesday, DayOfWeek.Friday };
            foreach (var gun in mehmetGunler)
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

            await context.SaveChangesAsync();
        }
    }

    private static async Task<ApplicationUser> KullaniciOlusturAsync(
        UserManager<ApplicationUser> userManager,
        string email,
        string adSoyad,
        string sifre,
        string rol)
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
