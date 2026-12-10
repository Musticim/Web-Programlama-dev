using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.DTOs;
using VetKlinik.Models;
using VetKlinik.Services;

namespace VetKlinik.Controllers.Api;

[ApiController]
[Route("api/evcilhayvanlar")]
[Authorize(Policy = "ApiPolicy")]
public class EvcilHayvanApiController : ControllerBase
{
    private readonly IAsiService _asiService;

    public EvcilHayvanApiController(IAsiService asiService)
    {
        _asiService = asiService;
    }

    private string KullaniciId() => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
    private bool AdminMi() => User.IsInRole(Roller.Admin);

    [HttpGet("{id:int}/asilar")]
    public async Task<ActionResult<AsiTakvimiApiDto>> Asilar(int id)
    {
        var (hayvan, asilar, sonuc) = await _asiService.HayvaninAsilariniGetirAsync(id, KullaniciId(), AdminMi());

        if (sonuc.Bulunamadi)
        {
            return NotFound(new { hata = sonuc.HataMesaji ?? "Evcil hayvan bulunamadı." });
        }

        if (sonuc.Yetkisiz)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { hata = "Bu evcil hayvanın aşı kayıtlarına erişim yetkiniz yok." });
        }

        if (hayvan == null)
        {
            return NotFound(new { hata = "Evcil hayvan bulunamadı." });
        }

        var bugun = DateOnly.FromDateTime(DateTime.Today);
        var otuzGunSonra = bugun.AddDays(30);

        string DurumHesapla(AsiKaydi a)
        {
            if (!a.SonrakiDozTarihi.HasValue) return "Tek Doz";
            if (a.SonrakiDozTarihi.Value < bugun) return "Gecikmiş";
            if (a.SonrakiDozTarihi.Value <= otuzGunSonra) return "Yaklaşıyor";
            return "Planlı";
        }

        AsiKaydiApiDto DtoYap(AsiKaydi a) => new()
        {
            Id = a.Id,
            AsiAdi = a.AsiAdi,
            YapildigiTarih = a.YapildigiTarih.ToString("yyyy-MM-dd"),
            SonrakiDozTarihi = a.SonrakiDozTarihi?.ToString("yyyy-MM-dd"),
            Durum = DurumHesapla(a),
            Notlar = a.Notlar
        };

        var gecikmisler = asilar
            .Where(a => a.SonrakiDozTarihi.HasValue && a.SonrakiDozTarihi.Value < bugun)
            .OrderBy(a => a.SonrakiDozTarihi)
            .Select(DtoYap)
            .ToList();

        var gelecekler = asilar
            .Where(a => a.SonrakiDozTarihi.HasValue && a.SonrakiDozTarihi.Value >= bugun)
            .OrderBy(a => a.SonrakiDozTarihi)
            .Select(DtoYap)
            .ToList();

        return Ok(new AsiTakvimiApiDto
        {
            EvcilHayvanId = hayvan.Id,
            HayvanAdi = hayvan.Ad,
            Tur = hayvan.Tur,
            Irk = hayvan.Irk,
            ToplamAsiSayisi = asilar.Count,
            BirSonrakiAsi = gelecekler.FirstOrDefault(),
            GecikmisAsilar = gecikmisler,
            GelecekAsilar = gelecekler,
            TumAsilar = asilar.Select(DtoYap).ToList()
        });
    }
}
