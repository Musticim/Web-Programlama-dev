using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using VetKlinik.Data;
using Xunit;

namespace VetKlinik.Tests;

public class RestApiIntegrationTests : IClassFixture<VetKlinikWebFactory>
{
    private readonly VetKlinikWebFactory _factory;

    public RestApiIntegrationTests(VetKlinikWebFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task VeterinerlerApi_FiltreliVeDetay_DogruDurumKodlariDoner()
    {
        using var client = _factory.IstemciOlustur();

        var tumResp = await client.GetAsync("/api/veterinerler");
        Assert.Equal(HttpStatusCode.OK, tumResp.StatusCode);
        var tumJson = JsonDocument.Parse(await tumResp.Content.ReadAsStringAsync()).RootElement;
        Assert.Equal(3, tumJson.GetArrayLength());

        var egzotikResp = await client.GetAsync("/api/veterinerler?uzmanlik=egzotik");
        Assert.Equal(HttpStatusCode.OK, egzotikResp.StatusCode);
        var egzotikJson = JsonDocument.Parse(await egzotikResp.Content.ReadAsStringAsync()).RootElement;
        Assert.Equal(1, egzotikJson.GetArrayLength());
        Assert.Contains("Selin", egzotikJson[0].GetProperty("adSoyad").GetString());

        var yokResp = await client.GetAsync("/api/veterinerler/99999");
        Assert.Equal(HttpStatusCode.NotFound, yokResp.StatusCode);
        Assert.Contains("application/json", yokResp.Content.Headers.ContentType?.MediaType ?? string.Empty);
    }

    [Fact]
    public async Task UygunSaatlerApi_GecerliGecersizVeOlmayanHizmet_DogruDurumKodlariDoner()
    {
        using var client = _factory.IstemciOlustur();
        var (muayeneId, ayseId, _, _) = SeedIdleriniGetir();
        var carsamba = SonrakiCarsamba();

        var okResp = await client.GetAsync($"/api/randevular/uygun-saatler?hizmetId={muayeneId}&tarih={carsamba:yyyy-MM-dd}");
        Assert.Equal(HttpStatusCode.OK, okResp.StatusCode);
        var okJson = JsonDocument.Parse(await okResp.Content.ReadAsStringAsync()).RootElement;
        Assert.Contains(okJson.EnumerateArray(), x => x.GetProperty("veterinerId").GetInt32() == ayseId);

        var badResp = await client.GetAsync($"/api/randevular/uygun-saatler?hizmetId={muayeneId}&tarih=hatali-tarih");
        Assert.Equal(HttpStatusCode.BadRequest, badResp.StatusCode);

        var notFoundResp = await client.GetAsync($"/api/randevular/uygun-saatler?hizmetId=99999&tarih={carsamba:yyyy-MM-dd}");
        Assert.Equal(HttpStatusCode.NotFound, notFoundResp.StatusCode);
    }

    [Fact]
    public async Task AsiTakvimiApi_YetkisizSahipVeBaskaUye_401_200_403_404Doner()
    {
        var (_, _, pamukId, _) = SeedIdleriniGetir();

        using var anon = _factory.IstemciOlustur();
        var r401 = await anon.GetAsync($"/api/evcilhayvanlar/{pamukId}/asilar");
        Assert.Equal(HttpStatusCode.Unauthorized, r401.StatusCode);

        using var zeynep = _factory.IstemciOlustur("zeynep.demir@vetklinik.com", "123");
        var r200 = await zeynep.GetAsync($"/api/evcilhayvanlar/{pamukId}/asilar");
        Assert.Equal(HttpStatusCode.OK, r200.StatusCode);
        var doc = JsonDocument.Parse(await r200.Content.ReadAsStringAsync()).RootElement;
        Assert.Equal("Pamuk", doc.GetProperty("hayvanAdi").GetString());

        using var emre = _factory.IstemciOlustur("emre.celik@vetklinik.com", "123");
        var r403 = await emre.GetAsync($"/api/evcilhayvanlar/{pamukId}/asilar");
        Assert.Equal(HttpStatusCode.Forbidden, r403.StatusCode);

        var r404 = await zeynep.GetAsync("/api/evcilhayvanlar/99999/asilar");
        Assert.Equal(HttpStatusCode.NotFound, r404.StatusCode);
    }

    [Fact]
    public async Task RandevuOlusturApi_201Created_Cakisma400_BaskaHayvan403Doner()
    {
        var (muayeneId, ayseId, pamukId, zeytinId) = SeedIdleriniGetir();
        var slot = SonrakiCarsamba().AddHours(14);
        var istek = new
        {
            evcilHayvanId = pamukId,
            hizmetId = muayeneId,
            veterinerId = ayseId,
            tarihSaat = slot
        };

        using var anon = _factory.IstemciOlustur();
        var r401 = await anon.PostAsJsonAsync("/api/randevular", istek);
        Assert.Equal(HttpStatusCode.Unauthorized, r401.StatusCode);

        using var zeynep = _factory.IstemciOlustur("zeynep.demir@vetklinik.com", "123");
        var r201 = await zeynep.PostAsJsonAsync("/api/randevular", istek);
        Assert.Equal(HttpStatusCode.Created, r201.StatusCode);
        Assert.NotNull(r201.Headers.Location);

        var olusan = JsonDocument.Parse(await r201.Content.ReadAsStringAsync()).RootElement;
        var yeniId = olusan.GetProperty("id").GetInt32();
        Assert.Equal("Pamuk", olusan.GetProperty("evcilHayvanAdi").GetString());
        Assert.Equal("Bekliyor", olusan.GetProperty("durum").GetString());

        var rDetay = await zeynep.GetAsync($"/api/randevular/{yeniId}");
        Assert.Equal(HttpStatusCode.OK, rDetay.StatusCode);

        var rCakisma = await zeynep.PostAsJsonAsync("/api/randevular", istek);
        Assert.Equal(HttpStatusCode.BadRequest, rCakisma.StatusCode);

        var rBaskaHayvan = await zeynep.PostAsJsonAsync("/api/randevular", new
        {
            evcilHayvanId = zeytinId,
            hizmetId = muayeneId,
            veterinerId = ayseId,
            tarihSaat = slot.AddHours(1)
        });
        Assert.Equal(HttpStatusCode.Forbidden, rBaskaHayvan.StatusCode);
    }

    [Fact]
    public async Task HizmetCiroRaporuApi_SadeceAdminErisir()
    {
        using var anon = _factory.IstemciOlustur();
        Assert.Equal(HttpStatusCode.Unauthorized, (await anon.GetAsync("/api/raporlar/hizmet-ciro")).StatusCode);

        using var zeynep = _factory.IstemciOlustur("zeynep.demir@vetklinik.com", "123");
        Assert.Equal(HttpStatusCode.Forbidden, (await zeynep.GetAsync("/api/raporlar/hizmet-ciro")).StatusCode);

        using var admin = _factory.IstemciOlustur("b251210371@sakarya.edu.tr", "sau");
        var r200 = await admin.GetAsync("/api/raporlar/hizmet-ciro");
        Assert.Equal(HttpStatusCode.OK, r200.StatusCode);
        var rapor = JsonDocument.Parse(await r200.Content.ReadAsStringAsync()).RootElement;
        Assert.True(rapor.GetProperty("toplamRandevu").GetInt32() > 0);
        Assert.True(rapor.GetProperty("genelToplamCiro").GetDecimal() > 0);
    }

    [Fact]
    public async Task Mvc404SayfasiHtmlDoner_Api404JsonDoner()
    {
        using var client = _factory.IstemciOlustur();

        var mvcResp = await client.GetAsync("/olmayan-sayfa");
        Assert.Equal(HttpStatusCode.NotFound, mvcResp.StatusCode);
        var html = await mvcResp.Content.ReadAsStringAsync();
        Assert.Contains("Aradığınız Sayfa Bulunamadı", System.Net.WebUtility.HtmlDecode(html));

        var apiResp = await client.GetAsync("/api/veterinerler/99999");
        Assert.Equal(HttpStatusCode.NotFound, apiResp.StatusCode);
        Assert.Contains("application/json", apiResp.Content.Headers.ContentType?.MediaType ?? string.Empty);
    }

    [Fact]
    public async Task Veteriner_RandevuApiUzerindenRandevuOlusturamaz()
    {
        var (muayeneId, ayseId, pamukId, _) = SeedIdleriniGetir();
        var slot = SonrakiCarsamba().AddHours(14);

        using var veteriner = _factory.IstemciOlustur("ayse.yilmaz@vetklinik.com", "123");
        var resp = await veteriner.PostAsJsonAsync("/api/randevular", new
        {
            evcilHayvanId = pamukId,
            hizmetId = muayeneId,
            veterinerId = ayseId,
            tarihSaat = slot
        });

        Assert.Equal(HttpStatusCode.Forbidden, resp.StatusCode);
    }

    private (int MuayeneId, int AyseId, int PamukId, int ZeytinId) SeedIdleriniGetir()
    {
        using var scope = _factory.Services.CreateScope();
        var ctx = scope.ServiceProvider.GetRequiredService<VetKlinikContext>();
        var muayeneId = ctx.Hizmetler.First(h => h.Ad == "Genel Muayene").Id;
        var ayseId = ctx.Veterinerler.First(v => v.Email == "ayse.yilmaz@vetklinik.com").Id;
        var pamukId = ctx.EvcilHayvanlar.First(h => h.Ad == "Pamuk").Id;
        var zeytinId = ctx.EvcilHayvanlar.First(h => h.Ad == "Zeytin").Id;
        return (muayeneId, ayseId, pamukId, zeytinId);
    }

    private static DateTime SonrakiCarsamba()
    {
        var d = DateTime.Today.AddDays(1);
        while (d.DayOfWeek != DayOfWeek.Wednesday)
        {
            d = d.AddDays(1);
        }
        return d;
    }
}
