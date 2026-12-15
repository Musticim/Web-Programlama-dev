using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Models;
using VetKlinik.Services;
using VetKlinik.ViewModels;

namespace VetKlinik.Controllers;

[Authorize]
public class EvcilHayvanController : Controller
{
    private readonly IEvcilHayvanService _evcilHayvanService;
    private readonly IWebHostEnvironment _env;

    private static readonly string[] IzinliUzantilar = { ".jpg", ".jpeg", ".png", ".webp" };
    private const long MaksDosyaBoyutu = 2 * 1024 * 1024;

    public EvcilHayvanController(IEvcilHayvanService evcilHayvanService, IWebHostEnvironment env)
    {
        _evcilHayvanService = evcilHayvanService;
        _env = env;
    }

    private string KullaniciId() => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
    private bool AdminMi() => User.IsInRole(Roller.Admin);
    private bool VeterinerMi() => User.IsInRole(Roller.Veteriner);

    [Authorize(Roles = Roller.Admin + "," + Roller.Uye)]
    public async Task<IActionResult> Index(string? tur = null, string? q = null)
    {
        var tumListe = await _evcilHayvanService.ListeleAsync(KullaniciId(), AdminMi());
        ViewBag.Turler = tumListe
            .Select(h => h.Tur)
            .Distinct(StringComparer.CurrentCultureIgnoreCase)
            .OrderBy(t => t)
            .ToList();
        ViewBag.SeciliTur = tur;
        ViewBag.Arama = q;
        ViewBag.ToplamSayi = tumListe.Count;

        var gosterilecek = string.IsNullOrWhiteSpace(tur)
            ? tumListe
            : tumListe.Where(h => string.Equals(h.Tur, tur.Trim(), StringComparison.CurrentCultureIgnoreCase)).ToList();

        if (!string.IsNullOrWhiteSpace(q))
        {
            var aranan = q.Trim();
            bool adminMi = AdminMi();
            gosterilecek = gosterilecek
                .Where(h =>
                    h.Ad.Contains(aranan, StringComparison.CurrentCultureIgnoreCase) ||
                    h.Tur.Contains(aranan, StringComparison.CurrentCultureIgnoreCase) ||
                    (!string.IsNullOrWhiteSpace(h.Irk) && h.Irk.Contains(aranan, StringComparison.CurrentCultureIgnoreCase)) ||
                    (adminMi && h.Sahip != null && h.Sahip.AdSoyad.Contains(aranan, StringComparison.CurrentCultureIgnoreCase)))
                .ToList();
        }

        return View(gosterilecek);
    }

    [HttpGet]
    public async Task<IActionResult> Detay(int id)
    {
        var (hayvan, sonuc) = await _evcilHayvanService.DetayGetirAsync(id, KullaniciId(), AdminMi(), VeterinerMi());
        if (sonuc.Bulunamadi) return NotFound();
        if (sonuc.Yetkisiz) return Forbid();

        return View(hayvan);
    }

    [HttpGet]
    [Authorize(Roles = Roller.Admin + "," + Roller.Uye)]
    public IActionResult Ekle()
    {
        return View(new EvcilHayvanFormViewModel());
    }

    [HttpPost]
    [Authorize(Roles = Roller.Admin + "," + Roller.Uye)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ekle(EvcilHayvanFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var (fotoYolu, fotoHata) = await FotografKaydetAsync(model.Fotograf);
        if (fotoHata != null)
        {
            ModelState.AddModelError(nameof(model.Fotograf), fotoHata);
            return View(model);
        }

        var sonuc = await _evcilHayvanService.EkleAsync(model, KullaniciId(), fotoYolu);
        if (!sonuc.Basarili)
        {
            if (!string.IsNullOrEmpty(fotoYolu))
            {
                FotografDosyasiniSil(fotoYolu);
            }
            ModelState.AddModelError(string.Empty, sonuc.HataMesaji ?? "Evcil hayvan eklenemedi.");
            return View(model);
        }

        TempData["Mesaj"] = "Evcil hayvan kaydı oluşturuldu.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    [Authorize(Roles = Roller.Admin + "," + Roller.Uye)]
    public async Task<IActionResult> Duzenle(int id)
    {
        var (hayvan, sonuc) = await _evcilHayvanService.DetayGetirAsync(id, KullaniciId(), AdminMi());
        if (sonuc.Bulunamadi) return NotFound();
        if (sonuc.Yetkisiz) return Forbid();

        var model = new EvcilHayvanFormViewModel
        {
            Id = hayvan!.Id,
            Ad = hayvan.Ad,
            Tur = hayvan.Tur,
            Irk = hayvan.Irk,
            DogumTarihi = hayvan.DogumTarihi,
            Kilo = hayvan.Kilo,
            MevcutFotografYolu = hayvan.FotografYolu
        };

        return View(model);
    }

    [HttpPost]
    [Authorize(Roles = Roller.Admin + "," + Roller.Uye)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, EvcilHayvanFormViewModel model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var (yeniFoto, fotoHata) = await FotografKaydetAsync(model.Fotograf);
        if (fotoHata != null)
        {
            ModelState.AddModelError(nameof(model.Fotograf), fotoHata);
            return View(model);
        }

        var (sonuc, eskiFoto) = await _evcilHayvanService.GuncelleAsync(id, model, KullaniciId(), AdminMi(), yeniFoto);
        if (sonuc.Bulunamadi)
        {
            if (!string.IsNullOrEmpty(yeniFoto)) FotografDosyasiniSil(yeniFoto);
            return NotFound();
        }
        if (sonuc.Yetkisiz)
        {
            if (!string.IsNullOrEmpty(yeniFoto)) FotografDosyasiniSil(yeniFoto);
            return Forbid();
        }

        if (!sonuc.Basarili)
        {
            if (!string.IsNullOrEmpty(yeniFoto)) FotografDosyasiniSil(yeniFoto);
            ModelState.AddModelError(string.Empty, sonuc.HataMesaji ?? "Güncelleme yapılamadı.");
            return View(model);
        }

        if (!string.IsNullOrEmpty(yeniFoto) && !string.IsNullOrEmpty(eskiFoto))
        {
            FotografDosyasiniSil(eskiFoto);
        }

        TempData["Mesaj"] = "Evcil hayvan bilgileri güncellendi.";
        return RedirectToAction(nameof(Detay), new { id });
    }

    [HttpPost]
    [Authorize(Roles = Roller.Admin + "," + Roller.Uye)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Sil(int id)
    {
        var (sonuc, eskiFoto) = await _evcilHayvanService.SilAsync(id, KullaniciId(), AdminMi());
        if (sonuc.Bulunamadi) return NotFound();
        if (sonuc.Yetkisiz) return Forbid();

        if (sonuc.Basarili)
        {
            if (!string.IsNullOrEmpty(eskiFoto))
            {
                FotografDosyasiniSil(eskiFoto);
            }
            TempData["Mesaj"] = "Evcil hayvan kaydı silindi.";
        }
        else
        {
            TempData["Hata"] = sonuc.HataMesaji;
        }

        return RedirectToAction(nameof(Index));
    }

    private async Task<(string? Yol, string? Hata)> FotografKaydetAsync(IFormFile? dosya)
    {
        if (dosya == null || dosya.Length == 0)
            return (null, null);

        if (dosya.Length > MaksDosyaBoyutu)
            return (null, "Fotoğraf boyutu en fazla 2 MB olabilir.");

        var uzanti = Path.GetExtension(dosya.FileName).ToLowerInvariant();
        if (!IzinliUzantilar.Contains(uzanti))
            return (null, "Yalnızca .jpg, .jpeg, .png veya .webp dosyaları yüklenebilir.");

        var klasor = Path.Combine(_env.WebRootPath, "uploads", "hayvanlar");
        Directory.CreateDirectory(klasor);

        var dosyaAdi = $"{Guid.NewGuid():N}{uzanti}";
        var tamYol = Path.Combine(klasor, dosyaAdi);

        await using var akis = new FileStream(tamYol, FileMode.Create);
        await dosya.CopyToAsync(akis);

        return ($"/uploads/hayvanlar/{dosyaAdi}", null);
    }

    private void FotografDosyasiniSil(string goreceliYol)
    {
        var yuklemeKoku = Path.GetFullPath(Path.Combine(_env.WebRootPath, "uploads", "hayvanlar"));
        if (!yuklemeKoku.EndsWith(Path.DirectorySeparatorChar))
            yuklemeKoku += Path.DirectorySeparatorChar;

        var temizYol = goreceliYol.TrimStart('/', '\\').Replace('/', Path.DirectorySeparatorChar);
        var tamYol = Path.GetFullPath(Path.Combine(_env.WebRootPath, temizYol));

        if (!tamYol.StartsWith(yuklemeKoku, StringComparison.OrdinalIgnoreCase))
            return;

        if (System.IO.File.Exists(tamYol))
        {
            System.IO.File.Delete(tamYol);
        }
    }
}
