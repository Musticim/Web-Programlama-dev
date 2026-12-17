using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.ViewModels;

namespace VetKlinik.Services;

public class EvcilHayvanService : IEvcilHayvanService
{
    private readonly VetKlinikContext _context;

    public EvcilHayvanService(VetKlinikContext context)
    {
        _context = context;
    }

    public async Task<List<EvcilHayvan>> ListeleAsync(string kullaniciId, bool adminMi)
    {
        var sorgu = _context.EvcilHayvanlar
            .AsNoTracking()
            .Include(h => h.Sahip)
            .Include(h => h.Asilar)
            .AsQueryable();

        if (!adminMi)
        {
            sorgu = sorgu.Where(h => h.SahipId == kullaniciId);
        }

        return await sorgu
            .OrderBy(h => h.Ad)
            .ToListAsync();
    }

    public async Task<(EvcilHayvan? Hayvan, IslemSonucu Sonuc)> DetayGetirAsync(
        int id,
        string kullaniciId,
        bool adminMi,
        bool veterinerMi = false)
    {
        var hayvan = await _context.EvcilHayvanlar
            .AsNoTracking()
            .Include(h => h.Sahip)
            .Include(h => h.Asilar)
            .Include(h => h.Randevular)
                .ThenInclude(r => r.Hizmet)
            .Include(h => h.Randevular)
                .ThenInclude(r => r.Veteriner)
            .FirstOrDefaultAsync(h => h.Id == id);

        if (hayvan == null)
        {
            return (null, IslemSonucu.BulunamadiHatasi("Evcil hayvan bulunamadı."));
        }

        // IDOR kontrolü: sadece hayvanın sahibi, admin veya randevusu olan hekim erişebilir
        bool sahipMi = hayvan.SahipId == kullaniciId;
        bool randevuluVeterinerMi = veterinerMi && await _context.Randevular.AnyAsync(r =>
            r.EvcilHayvanId == id &&
            r.Veteriner != null &&
            r.Veteriner.KullaniciId == kullaniciId);

        if (!adminMi && !sahipMi && !randevuluVeterinerMi)
        {
            return (null, IslemSonucu.YetkiHatasi());
        }

        hayvan.Asilar = hayvan.Asilar
            .OrderByDescending(a => a.YapildigiTarih)
            .ToList();

        hayvan.Randevular = hayvan.Randevular
            .OrderByDescending(r => r.TarihSaat)
            .ToList();

        return (hayvan, IslemSonucu.Tamam());
    }

    public async Task<IslemSonucu> EkleAsync(EvcilHayvanFormViewModel model, string sahipId, string? fotografYolu)
    {
        var hayvan = new EvcilHayvan
        {
            Ad = model.Ad.Trim(),
            Tur = model.Tur.Trim(),
            Irk = string.IsNullOrWhiteSpace(model.Irk) ? null : model.Irk.Trim(),
            DogumTarihi = model.DogumTarihi,
            Kilo = model.Kilo,
            FotografYolu = fotografYolu,
            SahipId = sahipId
        };

        _context.EvcilHayvanlar.Add(hayvan);
        await _context.SaveChangesAsync();
        return IslemSonucu.Tamam();
    }

    public async Task<(IslemSonucu Sonuc, string? EskiFotografYolu)> GuncelleAsync(
        int id,
        EvcilHayvanFormViewModel model,
        string kullaniciId,
        bool adminMi,
        string? yeniFotografYolu)
    {
        var hayvan = await _context.EvcilHayvanlar.FindAsync(id);
        if (hayvan == null)
        {
            return (IslemSonucu.BulunamadiHatasi("Evcil hayvan bulunamadı."), null);
        }

        if (!adminMi && hayvan.SahipId != kullaniciId)
        {
            return (IslemSonucu.YetkiHatasi(), null);
        }

        var eskiFoto = hayvan.FotografYolu;
        hayvan.Ad = model.Ad.Trim();
        hayvan.Tur = model.Tur.Trim();
        hayvan.Irk = string.IsNullOrWhiteSpace(model.Irk) ? null : model.Irk.Trim();
        hayvan.DogumTarihi = model.DogumTarihi;
        hayvan.Kilo = model.Kilo;

        if (!string.IsNullOrEmpty(yeniFotografYolu))
        {
            hayvan.FotografYolu = yeniFotografYolu;
        }

        await _context.SaveChangesAsync();
        return (IslemSonucu.Tamam(), eskiFoto);
    }

    public async Task<(IslemSonucu Sonuc, string? EskiFotografYolu)> SilAsync(int id, string kullaniciId, bool adminMi)
    {
        var hayvan = await _context.EvcilHayvanlar.FindAsync(id);
        if (hayvan == null)
        {
            return (IslemSonucu.BulunamadiHatasi("Evcil hayvan bulunamadı."), null);
        }

        if (!adminMi && hayvan.SahipId != kullaniciId)
        {
            return (IslemSonucu.YetkiHatasi(), null);
        }

        if (await _context.Randevular.AnyAsync(r => r.EvcilHayvanId == id))
        {
            return (IslemSonucu.Hata("Bu evcil hayvana bağlı randevular olduğu için silinemez."), null);
        }

        var eskiFoto = hayvan.FotografYolu;
        _context.EvcilHayvanlar.Remove(hayvan);
        await _context.SaveChangesAsync();
        return (IslemSonucu.Tamam(), eskiFoto);
    }
}
