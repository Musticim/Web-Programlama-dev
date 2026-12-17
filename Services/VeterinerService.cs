using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.ViewModels;

namespace VetKlinik.Services;

public class VeterinerService : IVeterinerService
{
    private readonly VetKlinikContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public VeterinerService(VetKlinikContext context, UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    public async Task<List<Veteriner>> TumunuGetirAsync(int? hizmetId = null, string? uzmanlik = null)
    {
        var sorgu = _context.Veterinerler
            .AsNoTracking()
            .Include(v => v.VeterinerHizmetler)
                .ThenInclude(vh => vh.Hizmet)
            .Include(v => v.Musaitlikler)
            .AsQueryable();

        if (hizmetId.HasValue)
        {
            sorgu = sorgu.Where(v => v.VeterinerHizmetler.Any(vh => vh.HizmetId == hizmetId.Value));
        }

        var liste = await sorgu
            .OrderBy(v => v.AdSoyad)
            .ToListAsync();

        // SQLite Türkçe küçük-büyük harf dönüşümü yapmadığı için uzmanlık aramasını C# tarafında filtreliyoruz
        if (!string.IsNullOrWhiteSpace(uzmanlik))
        {
            var aranan = uzmanlik.Trim();
            liste = liste
                .Where(v => v.UzmanlikAlani.Contains(aranan, StringComparison.CurrentCultureIgnoreCase))
                .ToList();
        }

        return liste;
    }

    public async Task<Veteriner?> DetayGetirAsync(int id)
    {
        return await _context.Veterinerler
            .AsNoTracking()
            .Include(v => v.VeterinerHizmetler)
                .ThenInclude(vh => vh.Hizmet)
            .Include(v => v.Musaitlikler)
            .Include(v => v.Kullanici)
            .Include(v => v.Klinik)
            .FirstOrDefaultAsync(v => v.Id == id);
    }

    public async Task<IslemSonucu> EkleAsync(VeterinerEkleViewModel model)
    {
        var klinik = await _context.Klinikler.FirstOrDefaultAsync();
        if (klinik == null)
        {
            return IslemSonucu.Hata("Kayıtlı klinik bulunamadı.");
        }

        var kullanici = new ApplicationUser
        {
            UserName = model.Email.Trim(),
            Email = model.Email.Trim(),
            AdSoyad = model.AdSoyad.Trim(),
            PhoneNumber = string.IsNullOrWhiteSpace(model.Telefon) ? null : model.Telefon.Trim(),
            EmailConfirmed = true
        };

        var kullaniciSonuc = await _userManager.CreateAsync(kullanici, model.Sifre);
        if (!kullaniciSonuc.Succeeded)
        {
            return IslemSonucu.Hata(IdentityHatalariniBirlestir(kullaniciSonuc));
        }

        var rolSonuc = await _userManager.AddToRoleAsync(kullanici, Roller.Veteriner);
        if (!rolSonuc.Succeeded)
        {
            await _userManager.DeleteAsync(kullanici);
            return IslemSonucu.Hata(IdentityHatalariniBirlestir(rolSonuc));
        }

        var veteriner = new Veteriner
        {
            AdSoyad = model.AdSoyad.Trim(),
            UzmanlikAlani = model.UzmanlikAlani.Trim(),
            Telefon = string.IsNullOrWhiteSpace(model.Telefon) ? null : model.Telefon.Trim(),
            Email = model.Email.Trim(),
            KullaniciId = kullanici.Id,
            KlinikId = klinik.Id
        };

        var seciliIdler = await GecerliHizmetIdleriGetirAsync(model.SeciliHizmetIdler);
        foreach (var hizmetId in seciliIdler)
        {
            veteriner.VeterinerHizmetler.Add(new VeterinerHizmet { HizmetId = hizmetId });
        }

        try
        {
            _context.Veterinerler.Add(veteriner);
            await _context.SaveChangesAsync();
            return IslemSonucu.Tamam();
        }
        catch
        {
            await _userManager.DeleteAsync(kullanici);
            throw;
        }
    }

    public async Task<IslemSonucu> GuncelleAsync(int id, VeterinerDuzenleViewModel model)
    {
        var veteriner = await _context.Veterinerler
            .Include(v => v.VeterinerHizmetler)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (veteriner == null)
        {
            return IslemSonucu.Hata("Veteriner hekim bulunamadı.");
        }

        var yeniEmail = model.Email.Trim();
        var yeniAdSoyad = model.AdSoyad.Trim();
        var yeniTelefon = string.IsNullOrWhiteSpace(model.Telefon) ? null : model.Telefon.Trim();

        // Hekim bilgileri güncellenince bağlı Identity kullanıcı hesabını da eşitle
        if (!string.IsNullOrEmpty(veteriner.KullaniciId))
        {
            var kullanici = await _userManager.FindByIdAsync(veteriner.KullaniciId);
            if (kullanici != null)
            {
                kullanici.AdSoyad = yeniAdSoyad;
                kullanici.PhoneNumber = yeniTelefon;

                if (!string.Equals(kullanici.Email, yeniEmail, StringComparison.OrdinalIgnoreCase))
                {
                    kullanici.Email = yeniEmail;
                    kullanici.UserName = yeniEmail;
                }

                var guncelleSonuc = await _userManager.UpdateAsync(kullanici);
                if (!guncelleSonuc.Succeeded)
                {
                    return IslemSonucu.Hata(IdentityHatalariniBirlestir(guncelleSonuc));
                }
            }
        }

        veteriner.AdSoyad = yeniAdSoyad;
        veteriner.UzmanlikAlani = model.UzmanlikAlani.Trim();
        veteriner.Telefon = yeniTelefon;
        veteriner.Email = yeniEmail;

        _context.VeterinerHizmetler.RemoveRange(veteriner.VeterinerHizmetler);
        var seciliIdler = await GecerliHizmetIdleriGetirAsync(model.SeciliHizmetIdler);
        foreach (var hizmetId in seciliIdler)
        {
            veteriner.VeterinerHizmetler.Add(new VeterinerHizmet
            {
                VeterinerId = veteriner.Id,
                HizmetId = hizmetId
            });
        }

        await _context.SaveChangesAsync();
        return IslemSonucu.Tamam();
    }

    public async Task<IslemSonucu> SilAsync(int id)
    {
        var veteriner = await _context.Veterinerler.FindAsync(id);
        if (veteriner == null)
        {
            return IslemSonucu.Hata("Veteriner hekim bulunamadı.");
        }

        if (await _context.Randevular.AnyAsync(r => r.VeterinerId == id))
        {
            return IslemSonucu.Hata("Bu veteriner hekime bağlı randevular olduğu için silinemez.");
        }

        var kullaniciId = veteriner.KullaniciId;
        _context.Veterinerler.Remove(veteriner);
        await _context.SaveChangesAsync();

        if (!string.IsNullOrEmpty(kullaniciId))
        {
            bool hayvaniVar = await _context.EvcilHayvanlar.AnyAsync(h => h.SahipId == kullaniciId);
            if (!hayvaniVar)
            {
                var kullanici = await _userManager.FindByIdAsync(kullaniciId);
                if (kullanici != null)
                {
                    await _userManager.DeleteAsync(kullanici);
                }
            }
        }

        return IslemSonucu.Tamam();
    }

    public async Task<IslemSonucu> MusaitlikEkleAsync(MusaitlikEkleViewModel model)
    {
        if (model.BitisSaati <= model.BaslangicSaati)
        {
            return IslemSonucu.Hata("Bitiş saati, başlangıç saatinden sonra olmalıdır.");
        }

        var veteriner = await _context.Veterinerler
            .Include(v => v.Klinik)
            .FirstOrDefaultAsync(v => v.Id == model.VeterinerId);

        if (veteriner == null || veteriner.Klinik == null)
        {
            return IslemSonucu.Hata("Veteriner veya klinik bilgisi bulunamadı.");
        }

        if (model.BaslangicSaati < veteriner.Klinik.AcilisSaati || model.BitisSaati > veteriner.Klinik.KapanisSaati)
        {
            return IslemSonucu.Hata(
                $"Müsaitlik saatleri klinik çalışma saatleri ({veteriner.Klinik.AcilisSaati.ToString(@"hh\:mm")} - {veteriner.Klinik.KapanisSaati.ToString(@"hh\:mm")}) içinde olmalıdır.");
        }

        // SQLite TimeSpan karşılaştırmasını SQL'e çeviremediği için o günün saatlerini bellekte kontrol ediyoruz
        var gunlukKayitlar = await _context.VeterinerMusaitlikler
            .AsNoTracking()
            .Where(m => m.VeterinerId == model.VeterinerId && m.Gun == model.Gun)
            .ToListAsync();

        bool cakismaVar = gunlukKayitlar.Any(m =>
            m.BaslangicSaati < model.BitisSaati &&
            m.BitisSaati > model.BaslangicSaati);

        if (cakismaVar)
        {
            return IslemSonucu.Hata("Bu gün için girilen saat aralığı mevcut bir müsaitlik ile çakışıyor.");
        }

        _context.VeterinerMusaitlikler.Add(new VeterinerMusaitlik
        {
            VeterinerId = model.VeterinerId,
            Gun = model.Gun,
            BaslangicSaati = model.BaslangicSaati,
            BitisSaati = model.BitisSaati
        });

        await _context.SaveChangesAsync();
        return IslemSonucu.Tamam();
    }

    public async Task<IslemSonucu> MusaitlikSilAsync(int musaitlikId, int veterinerId)
    {
        var kayit = await _context.VeterinerMusaitlikler
            .FirstOrDefaultAsync(m => m.Id == musaitlikId && m.VeterinerId == veterinerId);

        if (kayit == null)
        {
            return IslemSonucu.Hata("Müsaitlik kaydı bulunamadı.");
        }

        var aktifRandevular = await _context.Randevular
            .AsNoTracking()
            .Where(r => r.VeterinerId == veterinerId
                && r.TarihSaat > DateTime.Now
                && r.Durum != RandevuDurumu.Reddedildi
                && r.Durum != RandevuDurumu.IptalEdildi)
            .ToListAsync();

        bool bagliRandevuVar = aktifRandevular.Any(r =>
            r.TarihSaat.DayOfWeek == kayit.Gun &&
            r.TarihSaat.TimeOfDay < kayit.BitisSaati &&
            r.BitisSaat.TimeOfDay > kayit.BaslangicSaati);

        if (bagliRandevuVar)
        {
            return IslemSonucu.Hata("Bu müsaitlik saatine bağlı aktif randevular bulunduğu için silinemez.");
        }

        _context.VeterinerMusaitlikler.Remove(kayit);
        await _context.SaveChangesAsync();
        return IslemSonucu.Tamam();
    }

    private async Task<List<int>> GecerliHizmetIdleriGetirAsync(List<int>? seciliIdler)
    {
        if (seciliIdler == null || seciliIdler.Count == 0)
            return new List<int>();

        var tekil = seciliIdler.Distinct().ToList();
        return await _context.Hizmetler
            .Where(h => tekil.Contains(h.Id))
            .Select(h => h.Id)
            .ToListAsync();
    }

    private static string IdentityHatalariniBirlestir(IdentityResult sonuc)
    {
        bool emailHatasiVar = sonuc.Errors.Any(e => e.Code == nameof(IdentityErrorDescriber.DuplicateEmail));
        var mesajlar = sonuc.Errors
            .Where(e => !(emailHatasiVar && e.Code == nameof(IdentityErrorDescriber.DuplicateUserName)))
            .Select(e => e.Description);

        return string.Join(" ", mesajlar);
    }
}
