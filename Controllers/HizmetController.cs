using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Models;
using VetKlinik.Services;
using VetKlinik.ViewModels;

namespace VetKlinik.Controllers;

[Authorize(Roles = Roller.Admin)]
public class HizmetController : Controller
{
    private readonly IHizmetService _hizmetService;

    public HizmetController(IHizmetService hizmetService)
    {
        _hizmetService = hizmetService;
    }

    public async Task<IActionResult> Index()
    {
        var hizmetler = await _hizmetService.TumunuGetirAsync();
        return View(hizmetler);
    }

    [HttpGet]
    public IActionResult Ekle()
    {
        return View(new HizmetFormViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ekle(HizmetFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var sonuc = await _hizmetService.EkleAsync(model);
        if (!sonuc.Basarili)
        {
            ModelState.AddModelError(string.Empty, sonuc.HataMesaji ?? "Hizmet eklenemedi.");
            return View(model);
        }

        TempData["Mesaj"] = "Hizmet eklendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Duzenle(int id)
    {
        var hizmet = await _hizmetService.IdIleGetirAsync(id);
        if (hizmet == null)
        {
            return NotFound();
        }

        var model = new HizmetFormViewModel
        {
            Id = hizmet.Id,
            Ad = hizmet.Ad,
            Aciklama = hizmet.Aciklama,
            SureDakika = hizmet.SureDakika,
            Ucret = hizmet.Ucret
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, HizmetFormViewModel model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var sonuc = await _hizmetService.GuncelleAsync(id, model);
        if (!sonuc.Basarili)
        {
            ModelState.AddModelError(string.Empty, sonuc.HataMesaji ?? "Hizmet güncellenemedi.");
            return View(model);
        }

        TempData["Mesaj"] = "Hizmet güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Sil(int id)
    {
        var sonuc = await _hizmetService.SilAsync(id);
        if (sonuc.Basarili)
        {
            TempData["Mesaj"] = "Hizmet silindi.";
        }
        else
        {
            TempData["Hata"] = sonuc.HataMesaji;
        }

        return RedirectToAction(nameof(Index));
    }
}
