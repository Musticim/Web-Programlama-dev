using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Models;
using VetKlinik.Services;
using VetKlinik.ViewModels;

namespace VetKlinik.Controllers;

[Authorize]
public class AsiController : Controller
{
    private readonly IAsiService _asiService;
    private readonly IEvcilHayvanService _evcilHayvanService;

    public AsiController(IAsiService asiService, IEvcilHayvanService evcilHayvanService)
    {
        _asiService = asiService;
        _evcilHayvanService = evcilHayvanService;
    }

    private string KullaniciId() => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
    private bool AdminMi() => User.IsInRole(Roller.Admin);
    private bool VeterinerMi() => User.IsInRole(Roller.Veteriner);

    [HttpGet]
    public async Task<IActionResult> Ekle(int evcilHayvanId)
    {
        var (hayvan, sonuc) = await _evcilHayvanService.DetayGetirAsync(evcilHayvanId, KullaniciId(), AdminMi(), VeterinerMi());
        if (sonuc.Bulunamadi) return NotFound();
        if (sonuc.Yetkisiz) return Forbid();

        var model = new AsiFormViewModel
        {
            EvcilHayvanId = hayvan!.Id,
            EvcilHayvanAdi = hayvan.Ad
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ekle(AsiFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var sonuc = await _asiService.EkleAsync(model, KullaniciId(), AdminMi(), VeterinerMi());
        if (sonuc.Bulunamadi) return NotFound();
        if (sonuc.Yetkisiz) return Forbid();

        if (!sonuc.Basarili)
        {
            ModelState.AddModelError(string.Empty, sonuc.HataMesaji ?? "Aşı kaydı eklenemedi.");
            return View(model);
        }

        TempData["Mesaj"] = "Aşı kaydı eklendi.";
        return RedirectToAction("Detay", "EvcilHayvan", new { id = model.EvcilHayvanId });
    }

    [HttpGet]
    [Authorize(Roles = Roller.Admin + "," + Roller.Uye)]
    public async Task<IActionResult> Duzenle(int id)
    {
        var (asi, sonuc) = await _asiService.IdIleGetirAsync(id, KullaniciId(), AdminMi());
        if (sonuc.Bulunamadi) return NotFound();
        if (sonuc.Yetkisiz) return Forbid();

        var model = new AsiFormViewModel
        {
            Id = asi!.Id,
            EvcilHayvanId = asi.EvcilHayvanId,
            EvcilHayvanAdi = asi.EvcilHayvan?.Ad,
            AsiAdi = asi.AsiAdi,
            YapildigiTarih = asi.YapildigiTarih,
            SonrakiDozTarihi = asi.SonrakiDozTarihi,
            Notlar = asi.Notlar
        };

        return View(model);
    }

    [HttpPost]
    [Authorize(Roles = Roller.Admin + "," + Roller.Uye)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, AsiFormViewModel model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var (sonuc, hayvanId) = await _asiService.GuncelleAsync(id, model, KullaniciId(), AdminMi());
        if (sonuc.Bulunamadi) return NotFound();
        if (sonuc.Yetkisiz) return Forbid();

        if (!sonuc.Basarili)
        {
            ModelState.AddModelError(string.Empty, sonuc.HataMesaji ?? "Aşı kaydı güncellenemedi.");
            return View(model);
        }

        TempData["Mesaj"] = "Aşı kaydı güncellendi.";
        return RedirectToAction("Detay", "EvcilHayvan", new { id = hayvanId ?? model.EvcilHayvanId });
    }

    [HttpPost]
    [Authorize(Roles = Roller.Admin + "," + Roller.Uye)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Sil(int id, int evcilHayvanId)
    {
        var (sonuc, hayvanId) = await _asiService.SilAsync(id, KullaniciId(), AdminMi());
        if (sonuc.Bulunamadi) return NotFound();
        if (sonuc.Yetkisiz) return Forbid();

        if (sonuc.Basarili)
        {
            TempData["Mesaj"] = "Aşı kaydı silindi.";
        }
        else
        {
            TempData["Hata"] = sonuc.HataMesaji;
        }

        return RedirectToAction("Detay", "EvcilHayvan", new { id = hayvanId ?? evcilHayvanId });
    }
}
