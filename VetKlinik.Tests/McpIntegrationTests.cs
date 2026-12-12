using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using VetKlinik.Data;
using Xunit;

namespace VetKlinik.Tests;

public class McpIntegrationTests : IClassFixture<VetKlinikWebFactory>
{
    private readonly VetKlinikWebFactory _factory;

    public McpIntegrationTests(VetKlinikWebFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task McpEndpoint_YetkisizVeHataliSifre_401BasicChallengeDoner()
    {
        using var anon = _factory.IstemciOlustur();
        var resp401 = await McpIstekGonderAsync(anon, new
        {
            jsonrpc = "2.0",
            id = 1,
            method = "initialize",
            @params = new
            {
                protocolVersion = "2025-03-26",
                capabilities = new { },
                clientInfo = new { name = "xunit", version = "1.0" }
            }
        });

        Assert.Equal(HttpStatusCode.Unauthorized, resp401.StatusCode);
        Assert.Contains(resp401.Headers.WwwAuthenticate, h => h.Scheme == "Basic");

        using var hatali = _factory.IstemciOlustur("zeynep.demir@vetklinik.com", "yanlis");
        var respHatali = await McpIstekGonderAsync(hatali, new
        {
            jsonrpc = "2.0",
            id = 2,
            method = "tools/list",
            @params = new { }
        });

        Assert.Equal(HttpStatusCode.Unauthorized, respHatali.StatusCode);
    }

    [Fact]
    public async Task Mcp_InitializeVeToolsList_BesAraciDondurur()
    {
        using var zeynep = _factory.IstemciOlustur("zeynep.demir@vetklinik.com", "123");

        var initResp = await McpIstekGonderAsync(zeynep, new
        {
            jsonrpc = "2.0",
            id = 1,
            method = "initialize",
            @params = new
            {
                protocolVersion = "2025-03-26",
                capabilities = new { },
                clientInfo = new { name = "xunit", version = "1.0" }
            }
        });
        Assert.Equal(HttpStatusCode.OK, initResp.StatusCode);

        var listResp = await McpIstekGonderAsync(zeynep, new
        {
            jsonrpc = "2.0",
            id = 2,
            method = "tools/list",
            @params = new { }
        });
        Assert.Equal(HttpStatusCode.OK, listResp.StatusCode);

        var rpc = McpYanitCoz(await listResp.Content.ReadAsStringAsync());
        var araclar = rpc.GetProperty("result").GetProperty("tools")
            .EnumerateArray()
            .Select(t => t.GetProperty("name").GetString())
            .ToHashSet();

        Assert.Contains("evcil_hayvanlarim", araclar);
        Assert.Contains("hizmetleri_listele", araclar);
        Assert.Contains("uygun_saatler", araclar);
        Assert.Contains("asi_takvimi", araclar);
        Assert.Contains("randevu_olustur", araclar);
    }

    [Fact]
    public async Task Mcp_EvcilHayvanlarimVeAsiTakvimi_KullaniciIzolasyonuUygular()
    {
        using var zeynep = _factory.IstemciOlustur("zeynep.demir@vetklinik.com", "123");

        var petsData = await AracCagirAsync(zeynep, "evcil_hayvanlarim", new { });
        Assert.True(petsData.GetProperty("basarili").GetBoolean());
        var adlar = petsData.GetProperty("evcilHayvanlar")
            .EnumerateArray()
            .Select(p => p.GetProperty("ad").GetString())
            .ToHashSet();
        Assert.Contains("Pamuk", adlar);
        Assert.DoesNotContain("Zeytin", adlar);

        var pamukAsi = await AracCagirAsync(zeynep, "asi_takvimi", new { hayvanAdi = "Pamuk" });
        Assert.True(pamukAsi.GetProperty("basarili").GetBoolean());
        Assert.True(pamukAsi.TryGetProperty("birSonrakiAsi", out _));
        Assert.True(pamukAsi.GetProperty("toplamAsiSayisi").GetInt32() > 0);

        var zeytinAsi = await AracCagirAsync(zeynep, "asi_takvimi", new { hayvanAdi = "Zeytin" });
        Assert.False(zeytinAsi.GetProperty("basarili").GetBoolean());
    }

    [Fact]
    public async Task Mcp_RandevuOlustur_BekliyorOlustururVeCakismayiAciklar()
    {
        using var scope = _factory.Services.CreateScope();
        var ctx = scope.ServiceProvider.GetRequiredService<VetKlinikContext>();
        var muayeneId = ctx.Hizmetler.First(h => h.Ad == "Genel Muayene").Id;
        var ayseId = ctx.Veterinerler.First(v => v.Email == "ayse.yilmaz@vetklinik.com").Id;

        var d = DateTime.Today.AddDays(1);
        while (d.DayOfWeek != DayOfWeek.Wednesday)
        {
            d = d.AddDays(1);
        }
        var tarihSaat = $"{d:yyyy-MM-dd}T15:00";

        using var zeynep = _factory.IstemciOlustur("zeynep.demir@vetklinik.com", "123");

        var ilk = await AracCagirAsync(zeynep, "randevu_olustur", new
        {
            hayvanAdi = "Pamuk",
            hizmetId = muayeneId,
            veterinerId = ayseId,
            tarihSaat
        });
        Assert.True(ilk.GetProperty("basarili").GetBoolean());
        Assert.Equal("Bekliyor", ilk.GetProperty("randevu").GetProperty("durum").GetString());

        var cakisma = await AracCagirAsync(zeynep, "randevu_olustur", new
        {
            hayvanAdi = "Pamuk",
            hizmetId = muayeneId,
            veterinerId = ayseId,
            tarihSaat
        });
        Assert.False(cakisma.GetProperty("basarili").GetBoolean());
        Assert.False(string.IsNullOrWhiteSpace(cakisma.GetProperty("hata").GetString()));

        var baskaHayvan = await AracCagirAsync(zeynep, "randevu_olustur", new
        {
            hayvanAdi = "Zeytin",
            hizmetId = muayeneId,
            veterinerId = ayseId,
            tarihSaat = $"{d:yyyy-MM-dd}T16:00"
        });
        Assert.False(baskaHayvan.GetProperty("basarili").GetBoolean());
    }

    private async Task<JsonElement> AracCagirAsync(HttpClient client, string aracAdi, object argumanlar)
    {
        var resp = await McpIstekGonderAsync(client, new
        {
            jsonrpc = "2.0",
            id = 10,
            method = "tools/call",
            @params = new { name = aracAdi, arguments = argumanlar }
        });
        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);

        var rpc = McpYanitCoz(await resp.Content.ReadAsStringAsync());
        var metin = rpc.GetProperty("result").GetProperty("content")[0].GetProperty("text").GetString()!;
        return JsonDocument.Parse(metin).RootElement;
    }

    private static async Task<HttpResponseMessage> McpIstekGonderAsync(HttpClient client, object payload)
    {
        using var req = new HttpRequestMessage(HttpMethod.Post, "/mcp")
        {
            Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json")
        };
        req.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        req.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("text/event-stream"));
        return await client.SendAsync(req);
    }

    private static JsonElement McpYanitCoz(string raw)
    {
        var trimmed = raw.Trim();
        if (trimmed.StartsWith('{'))
        {
            return JsonDocument.Parse(trimmed).RootElement;
        }

        foreach (var satir in trimmed.Split('\n'))
        {
            var s = satir.Trim();
            if (s.StartsWith("data:", StringComparison.Ordinal))
            {
                var json = s[5..].Trim();
                if (!string.IsNullOrEmpty(json))
                {
                    return JsonDocument.Parse(json).RootElement;
                }
            }
        }

        throw new Xunit.Sdk.XunitException($"Beklenmeyen MCP yanıtı: {raw}");
    }
}
