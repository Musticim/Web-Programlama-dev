using System.Diagnostics;
using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Services;
using VetKlinik.ViewModels;

namespace VetKlinik.Controllers;

public class HomeController : Controller
{
    private readonly VetKlinikContext _context;
    private readonly IHizmetService _hizmetService;
    private readonly IVeterinerService _veterinerService;

    public HomeController(
        VetKlinikContext context,
        IHizmetService hizmetService,
        IVeterinerService veterinerService)
    {
        _context = context;
        _hizmetService = hizmetService;
        _veterinerService = veterinerService;
    }

    public async Task<IActionResult> Index()
    {
        var model = new AnaSayfaViewModel
        {
            Klinik = await _context.Klinikler.AsNoTracking().FirstOrDefaultAsync(),
            Hizmetler = await _hizmetService.TumunuGetirAsync(),
            Veterinerler = await _veterinerService.TumunuGetirAsync()
        };

        if (User.Identity?.IsAuthenticated == true &&
            !User.IsInRole(Roller.Admin) &&
            !User.IsInRole(Roller.Veteriner))
        {
            var kullaniciId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
            var sinir = DateOnly.FromDateTime(DateTime.Today.AddDays(30));

            var asilar = await _context.AsiKayitlari
                .AsNoTracking()
                .Include(a => a.EvcilHayvan)
                .Where(a => a.EvcilHayvan != null
                    && a.EvcilHayvan.SahipId == kullaniciId
                    && a.SonrakiDozTarihi.HasValue)
                .ToListAsync();

            model.YaklasanAsilar = asilar
                .Where(a => a.SonrakiDozTarihi!.Value <= sinir)
                .OrderBy(a => a.SonrakiDozTarihi!.Value)
                .Take(5)
                .ToList();
        }

        return View(model);
    }

    public async Task<IActionResult> Iletisim()
    {
        var model = new AnaSayfaViewModel
        {
            Klinik = await _context.Klinikler.AsNoTracking().FirstOrDefaultAsync(),
            Hizmetler = await _hizmetService.TumunuGetirAsync(),
            Veterinerler = await _veterinerService.TumunuGetirAsync()
        };

        return View(model);
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult DurumKodu(int kod)
    {
        ViewBag.DurumKodu = kod;
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
