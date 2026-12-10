using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.DTOs;
using VetKlinik.Services;

namespace VetKlinik.Controllers.Api;

[ApiController]
[Route("api/raporlar")]
[Authorize(Policy = "AdminApiPolicy")]
public class RaporlarApiController : ControllerBase
{
    private readonly IRandevuService _randevuService;

    public RaporlarApiController(IRandevuService randevuService)
    {
        _randevuService = randevuService;
    }

    [HttpGet("hizmet-ciro")]
    public async Task<ActionResult<HizmetCiroRaporuApiDto>> HizmetCiro()
    {
        var rapor = await _randevuService.HizmetCiroRaporuGetirAsync();

        var sonuc = new HizmetCiroRaporuApiDto
        {
            ToplamRandevu = rapor.Sum(x => x.RandevuSayisi),
            GenelToplamCiro = rapor.Sum(x => x.ToplamCiro),
            Hizmetler = rapor.Select(x => new HizmetCiroKalemiApiDto
            {
                HizmetId = x.HizmetId,
                HizmetAdi = x.HizmetAdi,
                RandevuSayisi = x.RandevuSayisi,
                ToplamCiro = x.ToplamCiro
            }).ToList()
        };

        return Ok(sonuc);
    }
}
