using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Services;
using VetKlinik.ViewModels;

namespace VetKlinik.Controllers;

[Authorize(Roles = Roller.Admin)]
public class AdminController : Controller
{
    private readonly VetKlinikContext _context;
    private readonly IRandevuService _randevuService;

    public AdminController(VetKlinikContext context, IRandevuService randevuService)
    {
        _context = context;
        _randevuService = randevuService;
    }

    public async Task<IActionResult> Index()
    {
        var klinik = await _context.Klinikler.AsNoTracking().FirstOrDefaultAsync();

        var model = new AdminPanelViewModel
        {
            KlinikAdi = klinik?.Ad ?? "Tanımlı Klinik Yok",
            AcilisSaati = klinik?.AcilisSaati ?? new TimeSpan(9, 0, 0),
            KapanisSaati = klinik?.KapanisSaati ?? new TimeSpan(18, 0, 0),
            HizmetSayisi = await _context.Hizmetler.CountAsync(),
            VeterinerSayisi = await _context.Veterinerler.CountAsync(),
            EvcilHayvanSayisi = await _context.EvcilHayvanlar.CountAsync(),
            ToplamRandevuSayisi = await _context.Randevular.CountAsync(),
            BekleyenRandevuSayisi = await _context.Randevular.CountAsync(r => r.Durum == RandevuDurumu.Bekliyor),
            HizmetRaporu = await _randevuService.HizmetCiroRaporuGetirAsync(),
            SonBekleyenRandevular = await _context.Randevular
                .AsNoTracking()
                .Include(r => r.EvcilHayvan)
                    .ThenInclude(h => h!.Sahip)
                .Include(r => r.Hizmet)
                .Include(r => r.Veteriner)
                .Where(r => r.Durum == RandevuDurumu.Bekliyor)
                .OrderBy(r => r.TarihSaat)
                .Take(5)
                .ToListAsync()
        };

        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Klinik()
    {
        var klinik = await _context.Klinikler.FirstOrDefaultAsync();
        if (klinik == null)
        {
            return NotFound();
        }

        await KlinikOzetYukleAsync();
        var model = new KlinikDuzenleViewModel
        {
            Id = klinik.Id,
            Ad = klinik.Ad,
            Adres = klinik.Adres,
            Telefon = klinik.Telefon,
            AcilisSaati = klinik.AcilisSaati,
            KapanisSaati = klinik.KapanisSaati
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Klinik(KlinikDuzenleViewModel model)
    {
        if (!ModelState.IsValid)
        {
            await KlinikOzetYukleAsync();
            return View(model);
        }

        var klinik = await _context.Klinikler.FindAsync(model.Id);
        if (klinik == null)
        {
            return NotFound();
        }

        var musaitlikler = await _context.VeterinerMusaitlikler
            .AsNoTracking()
            .Where(m => m.Veteriner != null && m.Veteriner.KlinikId == klinik.Id)
            .ToListAsync();

        if (musaitlikler.Any(m => m.BaslangicSaati < model.AcilisSaati || m.BitisSaati > model.KapanisSaati))
        {
            ModelState.AddModelError(string.Empty,
                "Mevcut veteriner müsaitlik saatleri yeni klinik çalışma saatlerinin dışında kalıyor. Önce ilgili hekim müsaitliklerini güncelleyin.");
            await KlinikOzetYukleAsync();
            return View(model);
        }

        klinik.Ad = model.Ad.Trim();
        klinik.Adres = model.Adres.Trim();
        klinik.Telefon = model.Telefon.Trim();
        klinik.AcilisSaati = model.AcilisSaati;
        klinik.KapanisSaati = model.KapanisSaati;

        await _context.SaveChangesAsync();
        TempData["Mesaj"] = "Klinik bilgileri güncellendi.";
        return RedirectToAction(nameof(Klinik));
    }

    private async Task KlinikOzetYukleAsync()
    {
        ViewBag.HizmetSayisi = await _context.Hizmetler.CountAsync();
        ViewBag.VeterinerSayisi = await _context.Veterinerler.CountAsync();
        ViewBag.RandevuSayisi = await _context.Randevular.CountAsync();
    }
}
