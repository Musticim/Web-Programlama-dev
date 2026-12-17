using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.ViewModels;

namespace VetKlinik.Services;

public class AsiService : IAsiService
{
    private readonly VetKlinikContext _context;

    public AsiService(VetKlinikContext context)
    {
        _context = context;
    }

    public async Task<(EvcilHayvan? Hayvan, List<AsiKaydi> Asilar, IslemSonucu Sonuc)> HayvaninAsilariniGetirAsync(
        int evcilHayvanId,
        string kullaniciId,
        bool adminMi)
    {
        var hayvan = await _context.EvcilHayvanlar
            .AsNoTracking()
            .Include(h => h.Asilar)
            .FirstOrDefaultAsync(h => h.Id == evcilHayvanId);

        if (hayvan == null)
        {
            return (null, new List<AsiKaydi>(), IslemSonucu.BulunamadiHatasi("Evcil hayvan bulunamadı."));
        }

        if (!adminMi && hayvan.SahipId != kullaniciId)
        {
            return (null, new List<AsiKaydi>(), IslemSonucu.YetkiHatasi());
        }

        var asilar = hayvan.Asilar
            .OrderByDescending(a => a.YapildigiTarih)
            .ToList();

        return (hayvan, asilar, IslemSonucu.Tamam());
    }

    public async Task<(EvcilHayvan? Hayvan, List<AsiKaydi> Asilar, IslemSonucu Sonuc)> HayvanAdiylaAsiTakvimiGetirAsync(
        string hayvanAdi,
        string kullaniciId,
        bool adminMi)
    {
        if (string.IsNullOrWhiteSpace(hayvanAdi))
        {
            return (null, new List<AsiKaydi>(), IslemSonucu.Hata("Hayvan adı belirtilmelidir."));
        }

        // SQLite Türkçe harflerde küçük-büyük dönüşümü yapmadığı için isim eşleşmesini C# tarafında yapıyoruz
        var aranan = hayvanAdi.Trim();
        var sorgu = _context.EvcilHayvanlar
            .AsNoTracking()
            .Include(h => h.Asilar)
            .AsQueryable();

        if (!adminMi)
        {
            sorgu = sorgu.Where(h => h.SahipId == kullaniciId);
        }

        var eslesenler = (await sorgu.ToListAsync())
            .Where(h => string.Equals(h.Ad, aranan, StringComparison.CurrentCultureIgnoreCase))
            .ToList();

        if (!eslesenler.Any())
        {
            return (null, new List<AsiKaydi>(), IslemSonucu.BulunamadiHatasi($"'{hayvanAdi}' isimli evcil hayvan bulunamadı."));
        }

        if (eslesenler.Count > 1)
        {
            return (null, new List<AsiKaydi>(), IslemSonucu.Hata($"'{hayvanAdi}' isminde birden fazla evcil hayvan bulundu."));
        }

        var hayvan = eslesenler[0];

        var asilar = hayvan.Asilar
            .OrderByDescending(a => a.YapildigiTarih)
            .ToList();

        return (hayvan, asilar, IslemSonucu.Tamam());
    }

    public async Task<(AsiKaydi? Asi, IslemSonucu Sonuc)> IdIleGetirAsync(int id, string kullaniciId, bool adminMi)
    {
        var asi = await _context.AsiKayitlari
            .AsNoTracking()
            .Include(a => a.EvcilHayvan)
            .FirstOrDefaultAsync(a => a.Id == id);

        if (asi == null || asi.EvcilHayvan == null)
        {
            return (null, IslemSonucu.BulunamadiHatasi("Aşı kaydı bulunamadı."));
        }

        if (!adminMi && asi.EvcilHayvan.SahipId != kullaniciId)
        {
            return (null, IslemSonucu.YetkiHatasi());
        }

        return (asi, IslemSonucu.Tamam());
    }

    public async Task<IslemSonucu> EkleAsync(AsiFormViewModel model, string kullaniciId, bool adminMi, bool veterinerMi = false)
    {
        var hayvan = await _context.EvcilHayvanlar.FindAsync(model.EvcilHayvanId);
        if (hayvan == null)
        {
            return IslemSonucu.BulunamadiHatasi("Evcil hayvan bulunamadı.");
        }

        bool randevuluVeterinerMi = veterinerMi && await _context.Randevular.AnyAsync(r =>
            r.EvcilHayvanId == model.EvcilHayvanId &&
            r.Veteriner != null &&
            r.Veteriner.KullaniciId == kullaniciId);

        if (!adminMi && hayvan.SahipId != kullaniciId && !randevuluVeterinerMi)
        {
            return IslemSonucu.YetkiHatasi();
        }

        if (model.SonrakiDozTarihi.HasValue && model.SonrakiDozTarihi.Value < model.YapildigiTarih)
        {
            return IslemSonucu.Hata("Sonraki doz tarihi, aşının yapıldığı tarihten önce olamaz.");
        }

        var asi = new AsiKaydi
        {
            EvcilHayvanId = model.EvcilHayvanId,
            AsiAdi = model.AsiAdi.Trim(),
            YapildigiTarih = model.YapildigiTarih,
            SonrakiDozTarihi = model.SonrakiDozTarihi,
            Notlar = string.IsNullOrWhiteSpace(model.Notlar) ? null : model.Notlar.Trim()
        };

        _context.AsiKayitlari.Add(asi);
        await _context.SaveChangesAsync();
        return IslemSonucu.Tamam();
    }

    public async Task<(IslemSonucu Sonuc, int? EvcilHayvanId)> GuncelleAsync(int id, AsiFormViewModel model, string kullaniciId, bool adminMi)
    {
        var asi = await _context.AsiKayitlari
            .Include(a => a.EvcilHayvan)
            .FirstOrDefaultAsync(a => a.Id == id);

        if (asi == null || asi.EvcilHayvan == null)
        {
            return (IslemSonucu.BulunamadiHatasi("Aşı kaydı bulunamadı."), null);
        }

        if (!adminMi && asi.EvcilHayvan.SahipId != kullaniciId)
        {
            return (IslemSonucu.YetkiHatasi(), null);
        }

        if (model.SonrakiDozTarihi.HasValue && model.SonrakiDozTarihi.Value < model.YapildigiTarih)
        {
            return (IslemSonucu.Hata("Sonraki doz tarihi, aşının yapıldığı tarihten önce olamaz."), asi.EvcilHayvanId);
        }

        asi.AsiAdi = model.AsiAdi.Trim();
        asi.YapildigiTarih = model.YapildigiTarih;
        asi.SonrakiDozTarihi = model.SonrakiDozTarihi;
        asi.Notlar = string.IsNullOrWhiteSpace(model.Notlar) ? null : model.Notlar.Trim();

        await _context.SaveChangesAsync();
        return (IslemSonucu.Tamam(), asi.EvcilHayvanId);
    }

    public async Task<(IslemSonucu Sonuc, int? EvcilHayvanId)> SilAsync(int id, string kullaniciId, bool adminMi)
    {
        var asi = await _context.AsiKayitlari
            .Include(a => a.EvcilHayvan)
            .FirstOrDefaultAsync(a => a.Id == id);

        if (asi == null || asi.EvcilHayvan == null)
        {
            return (IslemSonucu.BulunamadiHatasi("Aşı kaydı bulunamadı."), null);
        }

        if (!adminMi && asi.EvcilHayvan.SahipId != kullaniciId)
        {
            return (IslemSonucu.YetkiHatasi(), null);
        }

        int hayvanId = asi.EvcilHayvanId;
        _context.AsiKayitlari.Remove(asi);
        await _context.SaveChangesAsync();
        return (IslemSonucu.Tamam(), hayvanId);
    }
}
