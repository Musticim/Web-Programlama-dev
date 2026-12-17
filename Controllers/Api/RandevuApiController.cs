using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.DTOs;
using VetKlinik.Models;
using VetKlinik.Services;
using VetKlinik.ViewModels;

namespace VetKlinik.Controllers.Api;

// Entity yerine DTO döndüren randevu REST API uçları
[ApiController]
[Route("api/randevular")]
public class RandevuApiController : ControllerBase
{
    private readonly IRandevuService _randevuService;

    public RandevuApiController(IRandevuService randevuService)
    {
        _randevuService = randevuService;
    }

    private string KullaniciId() => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
    private bool AdminMi() => User.IsInRole(Roller.Admin);
    private bool VeterinerMi() => User.IsInRole(Roller.Veteriner);

    [HttpGet("uygun-saatler")]
    public async Task<ActionResult<List<UygunSaatApiDto>>> UygunSaatler(
        [FromQuery] int hizmetId,
        [FromQuery] string tarih,
        [FromQuery] int? veterinerId = null)
    {
        if (hizmetId <= 0)
        {
            return BadRequest(new { hata = "Geçerli bir hizmetId belirtilmelidir." });
        }

        if (!DateOnly.TryParseExact(tarih, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var seciliTarih))
        {
            return BadRequest(new { hata = "Tarih YYYY-MM-DD formatında olmalıdır (ör: 2026-12-16)." });
        }

        var (sonuclar, sonuc) = await _randevuService.UygunSaatleriGetirAsync(hizmetId, seciliTarih, veterinerId);
        if (sonuc.Bulunamadi)
        {
            return NotFound(new { hata = sonuc.HataMesaji ?? "Hizmet bulunamadı." });
        }

        if (!sonuc.Basarili)
        {
            return BadRequest(new { hata = sonuc.HataMesaji ?? "Uygun saatler getirilemedi." });
        }

        var dtoListe = sonuclar.Select(s => new UygunSaatApiDto
        {
            VeterinerId = s.VeterinerId,
            VeterinerAdSoyad = s.VeterinerAdSoyad,
            UzmanlikAlani = s.UzmanlikAlani,
            BosSaatler = s.BosSaatler
        }).ToList();

        return Ok(dtoListe);
    }

    [HttpGet("{id:int}")]
    [Authorize(Policy = "ApiPolicy")]
    public async Task<ActionResult<RandevuApiDto>> Detay(int id)
    {
        var (randevu, sonuc) = await _randevuService.DetayGetirAsync(id, KullaniciId(), AdminMi(), VeterinerMi());
        if (sonuc.Bulunamadi)
        {
            return NotFound(new { hata = sonuc.HataMesaji ?? "Randevu bulunamadı." });
        }

        if (sonuc.Yetkisiz)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { hata = "Bu randevuya erişim yetkiniz yok." });
        }

        if (randevu == null)
        {
            return NotFound(new { hata = "Randevu bulunamadı." });
        }

        return Ok(DtoDonustur(randevu));
    }

    [HttpPost]
    [Authorize(Policy = "ApiPolicy")]
    public async Task<ActionResult<RandevuApiDto>> Olustur([FromBody] RandevuOlusturApiRequest istek)
    {
        if (VeterinerMi() && !AdminMi())
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { hata = "Veteriner hekim hesapları üzerinden randevu oluşturulamaz." });
        }

        var model = new RandevuOlusturViewModel
        {
            EvcilHayvanId = istek.EvcilHayvanId,
            HizmetId = istek.HizmetId,
            VeterinerId = istek.VeterinerId,
            TarihSaat = istek.TarihSaat
        };

        var (randevu, sonuc) = await _randevuService.OlusturAsync(model, KullaniciId(), AdminMi());
        if (sonuc.Bulunamadi)
        {
            return NotFound(new { hata = sonuc.HataMesaji });
        }

        if (sonuc.Yetkisiz)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { hata = "Bu evcil hayvan için randevu oluşturma yetkiniz yok." });
        }

        if (!sonuc.Basarili || randevu == null)
        {
            return BadRequest(new { hata = sonuc.HataMesaji ?? "Randevu oluşturulamadı." });
        }

        var (detay, _) = await _randevuService.DetayGetirAsync(randevu.Id, KullaniciId(), AdminMi(), VeterinerMi());
        var dto = DtoDonustur(detay ?? randevu);

        return CreatedAtAction(nameof(Detay), new { id = randevu.Id }, dto);
    }

    private static RandevuApiDto DtoDonustur(Randevu r) => new()
    {
        Id = r.Id,
        EvcilHayvanId = r.EvcilHayvanId,
        EvcilHayvanAdi = r.EvcilHayvan?.Ad ?? string.Empty,
        HizmetId = r.HizmetId,
        HizmetAdi = r.Hizmet?.Ad ?? string.Empty,
        VeterinerId = r.VeterinerId,
        VeterinerAdSoyad = r.Veteriner?.AdSoyad ?? string.Empty,
        TarihSaat = r.TarihSaat.ToString("yyyy-MM-ddTHH:mm"),
        SureDakika = r.SureDakika,
        Ucret = r.Ucret,
        Durum = r.Durum.ToString(),
        MuayeneNotu = r.MuayeneNotu
    };
}
