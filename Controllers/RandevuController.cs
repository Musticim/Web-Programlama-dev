using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Models;
using VetKlinik.Services;
using VetKlinik.ViewModels;

namespace VetKlinik.Controllers;

[Authorize]
public class RandevuController : Controller
{
    private readonly IRandevuService _randevuService;
    private readonly IEvcilHayvanService _evcilHayvanService;
    private readonly IHizmetService _hizmetService;
    private readonly IVeterinerService _veterinerService;

    public RandevuController(
        IRandevuService randevuService,
        IEvcilHayvanService evcilHayvanService,
        IHizmetService hizmetService,
        IVeterinerService veterinerService)
    {
        _randevuService = randevuService;
        _evcilHayvanService = evcilHayvanService;
        _hizmetService = hizmetService;
        _veterinerService = veterinerService;
    }

    private string KullaniciId() => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
    private bool AdminMi() => User.IsInRole(Roller.Admin);
    private bool VeterinerMi() => User.IsInRole(Roller.Veteriner);

    public async Task<IActionResult> Index(string? durum = null, string? q = null)
    {
        var tumListe = await _randevuService.ListeleAsync(KullaniciId(), AdminMi(), VeterinerMi());

        ViewBag.TumSayi = tumListe.Count;
        ViewBag.BekleyenSayi = tumListe.Count(r => r.Durum == RandevuDurumu.Bekliyor);
        ViewBag.OnayliSayi = tumListe.Count(r => r.Durum == RandevuDurumu.Onaylandi);
        ViewBag.TamamlananSayi = tumListe.Count(r => r.Durum == RandevuDurumu.Tamamlandi);
        ViewBag.IptalRedSayi = tumListe.Count(r => r.Durum == RandevuDurumu.IptalEdildi || r.Durum == RandevuDurumu.Reddedildi);
        ViewBag.SeciliDurum = durum;
        ViewBag.Arama = q;

        var gosterilecek = tumListe;
        if (string.Equals(durum, "IptalRed", StringComparison.OrdinalIgnoreCase))
        {
            gosterilecek = tumListe
                .Where(r => r.Durum == RandevuDurumu.IptalEdildi || r.Durum == RandevuDurumu.Reddedildi)
                .ToList();
        }
        else if (!string.IsNullOrWhiteSpace(durum) && Enum.TryParse<RandevuDurumu>(durum, true, out var secili))
        {
            gosterilecek = tumListe.Where(r => r.Durum == secili).ToList();
        }

        if (!string.IsNullOrWhiteSpace(q))
        {
            var aranan = q.Trim();
            gosterilecek = gosterilecek
                .Where(r =>
                    (r.EvcilHayvan != null && r.EvcilHayvan.Ad.Contains(aranan, StringComparison.CurrentCultureIgnoreCase)) ||
                    (r.EvcilHayvan?.Sahip != null && r.EvcilHayvan.Sahip.AdSoyad.Contains(aranan, StringComparison.CurrentCultureIgnoreCase)) ||
                    (r.Hizmet != null && r.Hizmet.Ad.Contains(aranan, StringComparison.CurrentCultureIgnoreCase)) ||
                    (r.Veteriner != null && r.Veteriner.AdSoyad.Contains(aranan, StringComparison.CurrentCultureIgnoreCase)))
                .ToList();
        }

        return View(gosterilecek);
    }

    [HttpGet]
    public async Task<IActionResult> UygunSaatler(int hizmetId, DateOnly tarih, int? veterinerId = null, int? haricRandevuId = null)
    {
        var (sonuclar, sonuc) = await _randevuService.UygunSaatleriGetirAsync(hizmetId, tarih, veterinerId, haricRandevuId);
        if (!sonuc.Basarili)
        {
            return BadRequest(new { hata = sonuc.HataMesaji });
        }

        return Json(sonuclar);
    }

    [HttpGet]
    [Authorize(Roles = Roller.Admin + "," + Roller.Uye)]
    public async Task<IActionResult> Al(int? evcilHayvanId = null, int? hizmetId = null)
    {
        await FormSecenekleriniYukleAsync();
        var yarimSaatlikVarsayilan = DateTime.Today.AddDays(1).AddHours(10);

        var model = new RandevuOlusturViewModel { TarihSaat = yarimSaatlikVarsayilan };

        var hayvanlar = ViewBag.EvcilHayvanlar as List<EvcilHayvan> ?? new List<EvcilHayvan>();
        if (evcilHayvanId.HasValue && hayvanlar.Any(h => h.Id == evcilHayvanId.Value))
        {
            model.EvcilHayvanId = evcilHayvanId.Value;
        }

        var hizmetler = ViewBag.Hizmetler as List<Hizmet> ?? new List<Hizmet>();
        if (hizmetId.HasValue && hizmetler.Any(h => h.Id == hizmetId.Value))
        {
            model.HizmetId = hizmetId.Value;
        }

        return View(model);
    }

    [HttpPost]
    [Authorize(Roles = Roller.Admin + "," + Roller.Uye)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Al(RandevuOlusturViewModel model)
    {
        if (!ModelState.IsValid)
        {
            await FormSecenekleriniYukleAsync();
            return View(model);
        }

        var (randevu, sonuc) = await _randevuService.OlusturAsync(model, KullaniciId(), AdminMi());
        if (sonuc.Yetkisiz) return Forbid();

        if (!sonuc.Basarili || randevu == null)
        {
            ModelState.AddModelError(string.Empty, sonuc.HataMesaji ?? "Randevu oluşturulamadı.");
            await FormSecenekleriniYukleAsync();
            return View(model);
        }

        TempData["Mesaj"] = "Randevu talebiniz oluşturuldu. Onay bekleniyor.";
        return RedirectToAction(nameof(Detay), new { id = randevu.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Detay(int id)
    {
        var (randevu, sonuc) = await _randevuService.DetayGetirAsync(id, KullaniciId(), AdminMi(), VeterinerMi());
        if (sonuc.Bulunamadi) return NotFound();
        if (sonuc.Yetkisiz) return Forbid();

        return View(randevu);
    }

    [HttpGet]
    [Authorize(Roles = Roller.Admin + "," + Roller.Uye)]
    public async Task<IActionResult> Duzenle(int id)
    {
        var (randevu, sonuc) = await _randevuService.DetayGetirAsync(id, KullaniciId(), AdminMi(), false);
        if (sonuc.Bulunamadi) return NotFound();
        if (sonuc.Yetkisiz) return Forbid();

        if (randevu!.Durum != RandevuDurumu.Bekliyor)
        {
            TempData["Hata"] = "Yalnızca bekleyen randevular düzenlenebilir.";
            return RedirectToAction(nameof(Detay), new { id });
        }

        await FormSecenekleriniYukleAsync();
        var model = new RandevuDuzenleViewModel
        {
            Id = randevu.Id,
            EvcilHayvanId = randevu.EvcilHayvanId,
            HizmetId = randevu.HizmetId,
            VeterinerId = randevu.VeterinerId,
            TarihSaat = randevu.TarihSaat
        };

        return View(model);
    }

    [HttpPost]
    [Authorize(Roles = Roller.Admin + "," + Roller.Uye)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, RandevuDuzenleViewModel model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        if (!ModelState.IsValid)
        {
            await FormSecenekleriniYukleAsync();
            return View(model);
        }

        var sonuc = await _randevuService.GuncelleAsync(id, model, KullaniciId(), AdminMi());
        if (sonuc.Bulunamadi) return NotFound();
        if (sonuc.Yetkisiz) return Forbid();

        if (!sonuc.Basarili)
        {
            ModelState.AddModelError(string.Empty, sonuc.HataMesaji ?? "Randevu güncellenemedi.");
            await FormSecenekleriniYukleAsync();
            return View(model);
        }

        TempData["Mesaj"] = "Randevu bilgileri güncellendi.";
        return RedirectToAction(nameof(Detay), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Onayla(int id, string? returnUrl = null)
    {
        return await DurumIslemiYapAsync(id, RandevuDurumu.Onaylandi, "Randevu onaylandı.", returnUrl);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reddet(int id, string? returnUrl = null)
    {
        return await DurumIslemiYapAsync(id, RandevuDurumu.Reddedildi, "Randevu reddedildi.", returnUrl);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> IptalEt(int id, string? returnUrl = null)
    {
        return await DurumIslemiYapAsync(id, RandevuDurumu.IptalEdildi, "Randevu iptal edildi.", returnUrl);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MuayeneNotu(int id, string muayeneNotu)
    {
        var sonuc = await _randevuService.MuayeneNotuKaydetAsync(id, muayeneNotu, KullaniciId(), AdminMi(), VeterinerMi());
        if (sonuc.Bulunamadi) return NotFound();
        if (sonuc.Yetkisiz) return Forbid();

        if (sonuc.Basarili)
        {
            TempData["Mesaj"] = "Muayene notu kaydedildi ve randevu tamamlandı.";
        }
        else
        {
            TempData["Hata"] = sonuc.HataMesaji;
        }

        return RedirectToAction(nameof(Detay), new { id });
    }

    [HttpPost]
    [Authorize(Roles = Roller.Admin + "," + Roller.Uye)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Sil(int id)
    {
        var sonuc = await _randevuService.SilAsync(id, KullaniciId(), AdminMi());
        if (sonuc.Bulunamadi) return NotFound();
        if (sonuc.Yetkisiz) return Forbid();

        if (sonuc.Basarili)
        {
            TempData["Mesaj"] = "Randevu kaydı silindi.";
        }
        else
        {
            TempData["Hata"] = sonuc.HataMesaji;
        }

        return RedirectToAction(nameof(Index));
    }

    private async Task<IActionResult> DurumIslemiYapAsync(
        int id,
        RandevuDurumu yeniDurum,
        string basariMesaji,
        string? returnUrl)
    {
        var sonuc = await _randevuService.DurumGuncelleAsync(id, yeniDurum, KullaniciId(), AdminMi(), VeterinerMi());
        if (sonuc.Bulunamadi) return NotFound();
        if (sonuc.Yetkisiz) return Forbid();

        if (sonuc.Basarili)
        {
            TempData["Mesaj"] = basariMesaji;
        }
        else
        {
            TempData["Hata"] = sonuc.HataMesaji;
        }

        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            return LocalRedirect(returnUrl);
        }

        return RedirectToAction(nameof(Detay), new { id });
    }

    private async Task FormSecenekleriniYukleAsync()
    {
        ViewBag.EvcilHayvanlar = await _evcilHayvanService.ListeleAsync(KullaniciId(), AdminMi());
        ViewBag.Hizmetler = await _hizmetService.TumunuGetirAsync();
        ViewBag.Veterinerler = await _veterinerService.TumunuGetirAsync();
    }
}
