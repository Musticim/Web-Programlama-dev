using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.ViewModels;

namespace VetKlinik.Controllers;

public class HesapController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly VetKlinikContext _context;

    public HesapController(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        VetKlinikContext context)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _context = context;
    }

    [HttpGet]
    public IActionResult Giris(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction("Index", "Home");
        }

        ViewData["ReturnUrl"] = returnUrl;
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Giris(GirisViewModel model, string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction("Index", "Home");
        }

        ViewData["ReturnUrl"] = returnUrl;

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var sonuc = await _signInManager.PasswordSignInAsync(
            model.Email.Trim(),
            model.Sifre,
            model.BeniHatirla,
            lockoutOnFailure: false);

        if (sonuc.Succeeded)
        {
            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return LocalRedirect(returnUrl);
            }
            return RedirectToAction("Index", "Home");
        }

        ModelState.AddModelError(string.Empty, "E-posta veya şifre hatalı.");
        return View(model);
    }

    [HttpGet]
    public IActionResult Kayit()
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction("Index", "Home");
        }

        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Kayit(KayitViewModel model)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction("Index", "Home");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var kullanici = new ApplicationUser
        {
            UserName = model.Email.Trim(),
            Email = model.Email.Trim(),
            AdSoyad = model.AdSoyad.Trim(),
            PhoneNumber = string.IsNullOrWhiteSpace(model.Telefon) ? null : model.Telefon.Trim()
        };

        var sonuc = await _userManager.CreateAsync(kullanici, model.Sifre);
        if (sonuc.Succeeded)
        {
            var rolSonuc = await _userManager.AddToRoleAsync(kullanici, Roller.Uye);
            if (!rolSonuc.Succeeded)
            {
                await _userManager.DeleteAsync(kullanici);
                foreach (var hata in rolSonuc.Errors)
                {
                    ModelState.AddModelError(string.Empty, hata.Description);
                }
                return View(model);
            }

            await _signInManager.SignInAsync(kullanici, isPersistent: false);
            TempData["Mesaj"] = "Kayıt işlemi başarılı. Hoş geldiniz!";
            return RedirectToAction("Index", "Home");
        }

        // UserName ve Email aynı tutulduğu için aynı hatayı iki kez gösterme
        bool emailTekrarHatasiVar = sonuc.Errors.Any(e => e.Code == nameof(IdentityErrorDescriber.DuplicateEmail));
        foreach (var hata in sonuc.Errors)
        {
            if (emailTekrarHatasiVar && hata.Code == nameof(IdentityErrorDescriber.DuplicateUserName))
                continue;

            ModelState.AddModelError(string.Empty, hata.Description);
        }

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cikis()
    {
        await _signInManager.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }

    [Authorize]
    [HttpGet]
    public async Task<IActionResult> Profil()
    {
        var kullanici = await _userManager.GetUserAsync(User);
        if (kullanici == null) return Challenge();

        return View(await ProfilModeliOlusturAsync(kullanici));
    }

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ProfilGuncelle([Bind(Prefix = "Bilgi")] ProfilBilgiViewModel model)
    {
        var kullanici = await _userManager.GetUserAsync(User);
        if (kullanici == null) return Challenge();

        if (!ModelState.IsValid)
        {
            model.Email = kullanici.Email ?? string.Empty;
            var sayfaModeli = await ProfilModeliOlusturAsync(kullanici, bilgi: model);
            return View("Profil", sayfaModeli);
        }

        var yeniAdSoyad = model.AdSoyad.Trim();
        var yeniTelefon = string.IsNullOrWhiteSpace(model.Telefon) ? null : model.Telefon.Trim();

        kullanici.AdSoyad = yeniAdSoyad;
        kullanici.PhoneNumber = yeniTelefon;

        var guncelleSonuc = await _userManager.UpdateAsync(kullanici);
        if (!guncelleSonuc.Succeeded)
        {
            ViewBag.ProfilHatalari = guncelleSonuc.Errors.Select(e => e.Description).ToList();
            model.Email = kullanici.Email ?? string.Empty;
            return View("Profil", await ProfilModeliOlusturAsync(kullanici, bilgi: model));
        }

        // Giriş yapan kullanıcı veterinerse hekim tablosundaki ad ve telefonu da güncelle
        var veteriner = await _context.Veterinerler.FirstOrDefaultAsync(v => v.KullaniciId == kullanici.Id);
        if (veteriner != null)
        {
            veteriner.AdSoyad = yeniAdSoyad;
            veteriner.Telefon = yeniTelefon;
            await _context.SaveChangesAsync();
        }

        await _signInManager.RefreshSignInAsync(kullanici);
        TempData["Mesaj"] = "Profil bilgileriniz güncellendi.";
        return RedirectToAction(nameof(Profil));
    }

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SifreDegistir([Bind(Prefix = "Sifre")] SifreDegistirViewModel model)
    {
        var kullanici = await _userManager.GetUserAsync(User);
        if (kullanici == null) return Challenge();

        if (!ModelState.IsValid)
        {
            return View("Profil", await ProfilModeliOlusturAsync(kullanici, sifre: model));
        }

        var sifreSonuc = await _userManager.ChangePasswordAsync(kullanici, model.MevcutSifre, model.YeniSifre);
        if (!sifreSonuc.Succeeded)
        {
            ViewBag.SifreHatalari = sifreSonuc.Errors.Select(e => e.Description).ToList();
            return View("Profil", await ProfilModeliOlusturAsync(kullanici, sifre: model));
        }

        await _signInManager.RefreshSignInAsync(kullanici);
        TempData["Mesaj"] = "Şifreniz başarıyla güncellendi.";
        return RedirectToAction(nameof(Profil));
    }

    private async Task<ProfilSayfaViewModel> ProfilModeliOlusturAsync(
        ApplicationUser kullanici,
        ProfilBilgiViewModel? bilgi = null,
        SifreDegistirViewModel? sifre = null)
    {
        var roller = await _userManager.GetRolesAsync(kullanici);
        var rol = roller.FirstOrDefault() ?? Roller.Uye;
        return new ProfilSayfaViewModel
        {
            Bilgi = bilgi ?? new ProfilBilgiViewModel
            {
                AdSoyad = kullanici.AdSoyad,
                Email = kullanici.Email ?? string.Empty,
                Telefon = kullanici.PhoneNumber
            },
            Sifre = sifre ?? new SifreDegistirViewModel(),
            RolAdi = rol == Roller.Uye ? "Üye" : rol
        };
    }

    [HttpGet]
    public IActionResult ErisimEngellendi()
    {
        return View();
    }
}
