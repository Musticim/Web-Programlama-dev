using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Services;
using VetKlinik.ViewModels;

namespace VetKlinik.Controllers;

[Authorize(Roles = Roller.Admin)]
public class VeterinerController : Controller
{
    private readonly IVeterinerService _veterinerService;
    private readonly IHizmetService _hizmetService;
    private readonly VetKlinikContext _context;

    public VeterinerController(
        IVeterinerService veterinerService,
        IHizmetService hizmetService,
        VetKlinikContext context)
    {
        _veterinerService = veterinerService;
        _hizmetService = hizmetService;
        _context = context;
    }

    public async Task<IActionResult> Index(int? hizmetId = null, string? uzmanlik = null)
    {
        var veterinerler = await _veterinerService.TumunuGetirAsync(hizmetId, uzmanlik);

        ViewBag.Hizmetler = await _hizmetService.TumunuGetirAsync();
        ViewBag.SeciliHizmetId = hizmetId;
        ViewBag.Uzmanlik = uzmanlik;

        ViewBag.RandevuSayilari = await _context.Randevular
            .AsNoTracking()
            .Where(r => r.Durum == RandevuDurumu.Bekliyor || r.Durum == RandevuDurumu.Onaylandi)
            .GroupBy(r => r.VeterinerId)
            .ToDictionaryAsync(g => g.Key, g => g.Count());

        return View(veterinerler);
    }

    [HttpGet]
    public async Task<IActionResult> Ekle()
    {
        ViewBag.Hizmetler = await _hizmetService.TumunuGetirAsync();
        return View(new VeterinerEkleViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ekle(VeterinerEkleViewModel model)
    {
        if (!ModelState.IsValid)
        {
            ViewBag.Hizmetler = await _hizmetService.TumunuGetirAsync();
            return View(model);
        }

        var sonuc = await _veterinerService.EkleAsync(model);
        if (!sonuc.Basarili)
        {
            ModelState.AddModelError(string.Empty, sonuc.HataMesaji ?? "Veteriner eklenemedi.");
            ViewBag.Hizmetler = await _hizmetService.TumunuGetirAsync();
            return View(model);
        }

        TempData["Mesaj"] = "Veteriner hekim eklendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Duzenle(int id)
    {
        var veteriner = await _veterinerService.DetayGetirAsync(id);
        if (veteriner == null)
        {
            return NotFound();
        }

        var model = new VeterinerDuzenleViewModel
        {
            Id = veteriner.Id,
            AdSoyad = veteriner.AdSoyad,
            UzmanlikAlani = veteriner.UzmanlikAlani,
            Telefon = veteriner.Telefon,
            Email = veteriner.Email ?? veteriner.Kullanici?.Email ?? string.Empty,
            SeciliHizmetIdler = veteriner.VeterinerHizmetler.Select(vh => vh.HizmetId).ToList()
        };

        ViewBag.Hizmetler = await _hizmetService.TumunuGetirAsync();
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, VeterinerDuzenleViewModel model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        if (!ModelState.IsValid)
        {
            ViewBag.Hizmetler = await _hizmetService.TumunuGetirAsync();
            return View(model);
        }

        var sonuc = await _veterinerService.GuncelleAsync(id, model);
        if (!sonuc.Basarili)
        {
            ModelState.AddModelError(string.Empty, sonuc.HataMesaji ?? "Veteriner güncellenemedi.");
            ViewBag.Hizmetler = await _hizmetService.TumunuGetirAsync();
            return View(model);
        }

        TempData["Mesaj"] = "Veteriner hekim bilgileri güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Sil(int id)
    {
        var sonuc = await _veterinerService.SilAsync(id);
        if (sonuc.Basarili)
        {
            TempData["Mesaj"] = "Veteriner hekim silindi.";
        }
        else
        {
            TempData["Hata"] = sonuc.HataMesaji;
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Musaitlikler(int id)
    {
        var veteriner = await _veterinerService.DetayGetirAsync(id);
        if (veteriner == null || veteriner.Klinik == null)
        {
            return NotFound();
        }

        veteriner.Musaitlikler = veteriner.Musaitlikler
            .OrderBy(m => GunYardimcisi.SiraNo(m.Gun))
            .ThenBy(m => m.BaslangicSaati)
            .ToList();

        var model = new VeterinerMusaitlikSayfaViewModel
        {
            Veteriner = veteriner,
            Klinik = veteriner.Klinik,
            YeniMusaitlik = new MusaitlikEkleViewModel { VeterinerId = veteriner.Id }
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MusaitlikEkle(MusaitlikEkleViewModel model)
    {
        if (!ModelState.IsValid)
        {
            var ilkHata = ModelState.Values
                .SelectMany(v => v.Errors)
                .Select(e => e.ErrorMessage)
                .FirstOrDefault(m => !string.IsNullOrWhiteSpace(m));
            TempData["Hata"] = ilkHata ?? "Lütfen geçerli bir gün ve saat aralığı giriniz.";
            return RedirectToAction(nameof(Musaitlikler), new { id = model.VeterinerId });
        }

        var sonuc = await _veterinerService.MusaitlikEkleAsync(model);
        if (sonuc.Basarili)
        {
            TempData["Mesaj"] = "Müsaitlik saati eklendi.";
        }
        else
        {
            TempData["Hata"] = sonuc.HataMesaji;
        }

        return RedirectToAction(nameof(Musaitlikler), new { id = model.VeterinerId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MusaitlikSil(int id, int veterinerId)
    {
        var sonuc = await _veterinerService.MusaitlikSilAsync(id, veterinerId);
        if (sonuc.Basarili)
        {
            TempData["Mesaj"] = "Müsaitlik kaydı silindi.";
        }
        else
        {
            TempData["Hata"] = sonuc.HataMesaji;
        }

        return RedirectToAction(nameof(Musaitlikler), new { id = veterinerId });
    }
}
