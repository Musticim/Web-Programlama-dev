using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.ViewModels;

namespace VetKlinik.Services;

public class HizmetService : IHizmetService
{
    private readonly VetKlinikContext _context;

    public HizmetService(VetKlinikContext context)
    {
        _context = context;
    }

    public async Task<List<Hizmet>> TumunuGetirAsync()
    {
        return await _context.Hizmetler
            .AsNoTracking()
            .OrderBy(h => h.Ad)
            .ToListAsync();
    }

    public async Task<Hizmet?> IdIleGetirAsync(int id)
    {
        return await _context.Hizmetler
            .AsNoTracking()
            .FirstOrDefaultAsync(h => h.Id == id);
    }

    public async Task<IslemSonucu> EkleAsync(HizmetFormViewModel model)
    {
        var klinik = await _context.Klinikler.FirstOrDefaultAsync();
        if (klinik == null)
        {
            return IslemSonucu.Hata("Kayıtlı klinik bulunamadı.");
        }

        var hizmet = new Hizmet
        {
            Ad = model.Ad.Trim(),
            Aciklama = string.IsNullOrWhiteSpace(model.Aciklama) ? null : model.Aciklama.Trim(),
            SureDakika = model.SureDakika,
            Ucret = model.Ucret,
            KlinikId = klinik.Id
        };

        _context.Hizmetler.Add(hizmet);
        await _context.SaveChangesAsync();
        return IslemSonucu.Tamam();
    }

    public async Task<IslemSonucu> GuncelleAsync(int id, HizmetFormViewModel model)
    {
        var hizmet = await _context.Hizmetler.FindAsync(id);
        if (hizmet == null)
        {
            return IslemSonucu.Hata("Hizmet bulunamadı.");
        }

        hizmet.Ad = model.Ad.Trim();
        hizmet.Aciklama = string.IsNullOrWhiteSpace(model.Aciklama) ? null : model.Aciklama.Trim();
        hizmet.SureDakika = model.SureDakika;
        hizmet.Ucret = model.Ucret;

        await _context.SaveChangesAsync();
        return IslemSonucu.Tamam();
    }

    public async Task<IslemSonucu> SilAsync(int id)
    {
        var hizmet = await _context.Hizmetler.FindAsync(id);
        if (hizmet == null)
        {
            return IslemSonucu.Hata("Hizmet bulunamadı.");
        }

        if (await _context.Randevular.AnyAsync(r => r.HizmetId == id))
        {
            return IslemSonucu.Hata("Bu hizmete bağlı randevular olduğu için silinemez.");
        }

        _context.Hizmetler.Remove(hizmet);
        await _context.SaveChangesAsync();
        return IslemSonucu.Tamam();
    }
}
