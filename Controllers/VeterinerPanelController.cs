using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Services;
using VetKlinik.ViewModels;

namespace VetKlinik.Controllers;

[Authorize(Roles = Roller.Veteriner)]
public class VeterinerPanelController : Controller
{
    private readonly VetKlinikContext _context;
    private readonly IRandevuService _randevuService;

    public VeterinerPanelController(VetKlinikContext context, IRandevuService randevuService)
    {
        _context = context;
        _randevuService = randevuService;
    }

    private string KullaniciId() => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;

    public async Task<IActionResult> Index()
    {
        var kullaniciId = KullaniciId();
        var veteriner = await GirisYapanVeterineriGetirAsync(kullaniciId);
        if (veteriner == null)
        {
            return NotFound("Veteriner profil kaydı bulunamadı.");
        }

        var tumRandevular = (await _randevuService.ListeleAsync(kullaniciId, false, true))
            .Where(r => r.VeterinerId == veteriner.Id)
            .ToList();

        var model = new VeterinerPanelViewModel
        {
            Veteriner = veteriner,
            Klinik = veteriner.Klinik,
            ToplamRandevuSayisi = tumRandevular.Count,
            TamamlananRandevuSayisi = tumRandevular.Count(r => r.Durum == RandevuDurumu.Tamamlandi),
            BekleyenRandevular = tumRandevular
                .Where(r => r.Durum == RandevuDurumu.Bekliyor)
                .OrderBy(r => r.TarihSaat)
                .ToList(),
            YaklasanOnayliRandevular = tumRandevular
                .Where(r => r.Durum == RandevuDurumu.Onaylandi)
                .OrderBy(r => r.TarihSaat)
                .ToList(),
            TamamlananRandevular = tumRandevular
                .Where(r => r.Durum == RandevuDurumu.Tamamlandi)
                .OrderByDescending(r => r.TarihSaat)
                .Take(10)
                .ToList()
        };

        return View(model);
    }

    public async Task<IActionResult> Programim()
    {
        var veteriner = await GirisYapanVeterineriGetirAsync(KullaniciId());
        if (veteriner == null)
        {
            return NotFound("Veteriner profil kaydı bulunamadı.");
        }

        veteriner.Musaitlikler = veteriner.Musaitlikler
            .OrderBy(m => GunYardimcisi.SiraNo(m.Gun))
            .ThenBy(m => m.BaslangicSaati)
            .ToList();

        return View(veteriner);
    }

    private async Task<Veteriner?> GirisYapanVeterineriGetirAsync(string kullaniciId)
    {
        return await _context.Veterinerler
            .AsNoTracking()
            .Include(v => v.Klinik)
            .Include(v => v.VeterinerHizmetler)
                .ThenInclude(vh => vh.Hizmet)
            .Include(v => v.Musaitlikler)
            .FirstOrDefaultAsync(v => v.KullaniciId == kullaniciId);
    }
}
