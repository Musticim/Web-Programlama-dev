using Microsoft.AspNetCore.Mvc;
using VetKlinik.DTOs;
using VetKlinik.Models;
using VetKlinik.Services;

namespace VetKlinik.Controllers.Api;

// Hizmet ve uzmanlık alanına göre filtreleme yapan veteriner REST API uçları
[ApiController]
[Route("api/veterinerler")]
public class VeterinerlerApiController : ControllerBase
{
    private readonly IVeterinerService _veterinerService;

    public VeterinerlerApiController(IVeterinerService veterinerService)
    {
        _veterinerService = veterinerService;
    }

    [HttpGet]
    public async Task<ActionResult<List<VeterinerApiDto>>> Listele(
        [FromQuery] int? hizmetId = null,
        [FromQuery] string? uzmanlik = null)
    {
        var veterinerler = await _veterinerService.TumunuGetirAsync(hizmetId, uzmanlik);
        var dtoListe = veterinerler.Select(DtoDonustur).ToList();
        return Ok(dtoListe);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<VeterinerApiDto>> Detay(int id)
    {
        var veteriner = await _veterinerService.DetayGetirAsync(id);
        if (veteriner == null)
        {
            return NotFound(new { hata = "Veteriner hekim bulunamadı." });
        }

        return Ok(DtoDonustur(veteriner));
    }

    private static VeterinerApiDto DtoDonustur(Veteriner v) => new()
    {
        Id = v.Id,
        AdSoyad = v.AdSoyad,
        UzmanlikAlani = v.UzmanlikAlani,
        Telefon = v.Telefon,
        Email = v.Email,
        Hizmetler = v.VeterinerHizmetler
            .Select(vh => vh.Hizmet?.Ad)
            .Where(ad => !string.IsNullOrWhiteSpace(ad))
            .Select(ad => ad!)
            .OrderBy(ad => ad)
            .ToList(),
        Musaitlikler = v.Musaitlikler
            .OrderBy(m => GunYardimcisi.SiraNo(m.Gun))
            .ThenBy(m => m.BaslangicSaati)
            .Select(m => new MusaitlikApiDto
            {
                Gun = GunYardimcisi.TurkceAd(m.Gun),
                Baslangic = m.BaslangicSaati.ToString(@"hh\:mm"),
                Bitis = m.BitisSaati.ToString(@"hh\:mm")
            })
            .ToList()
    };
}
