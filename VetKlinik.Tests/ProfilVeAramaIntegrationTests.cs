using System.Net;
using System.Text.RegularExpressions;
using Microsoft.Extensions.DependencyInjection;
using VetKlinik.Data;
using Xunit;

namespace VetKlinik.Tests;

public class ProfilVeAramaIntegrationTests : IClassFixture<VetKlinikWebFactory>
{
    private readonly VetKlinikWebFactory _factory;

    public ProfilVeAramaIntegrationTests(VetKlinikWebFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task YetkisizKullaniciProfilSayfasindaGiriseYonlendirilir()
    {
        using var client = _factory.IstemciOlustur();
        var resp = await client.GetAsync("/Hesap/Profil");
        Assert.Equal(HttpStatusCode.Redirect, resp.StatusCode);
        Assert.Contains("/Hesap/Giris", resp.Headers.Location?.ToString() ?? string.Empty);
    }

    [Fact]
    public async Task UyeProfilBilgisiVeSifresiniGuncelleyebilir()
    {
        var cookies = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        using var client = _factory.IstemciOlustur();

        await GirisYapAsync(client, cookies, "emre.celik@vetklinik.com", "123");

        var (profilStatus, profilHtml) = await CookieGetAsync(client, cookies, "/Hesap/Profil");
        Assert.Equal(HttpStatusCode.OK, profilStatus);
        var token1 = AntiforgeryTokenBul(profilHtml);

        var guncelleResp = await CookiePostAsync(client, cookies, "/Hesap/ProfilGuncelle", new Dictionary<string, string>
        {
            ["Bilgi.AdSoyad"] = "Emre Çelik Güncel",
            ["Bilgi.Telefon"] = "0533 999 88 77",
            ["__RequestVerificationToken"] = token1
        });
        Assert.Equal(HttpStatusCode.Redirect, guncelleResp.StatusCode);

        var (_, guncelHtml) = await CookieGetAsync(client, cookies, "/Hesap/Profil");
        Assert.Contains("Emre Çelik Güncel", WebUtility.HtmlDecode(guncelHtml));
        var token2 = AntiforgeryTokenBul(guncelHtml);

        var sifreResp = await CookiePostAsync(client, cookies, "/Hesap/SifreDegistir", new Dictionary<string, string>
        {
            ["Sifre.MevcutSifre"] = "123",
            ["Sifre.YeniSifre"] = "yeni123",
            ["Sifre.YeniSifreTekrar"] = "yeni123",
            ["__RequestVerificationToken"] = token2
        });
        Assert.Equal(HttpStatusCode.Redirect, sifreResp.StatusCode);

        using var scope = _factory.Services.CreateScope();
        var ctx = scope.ServiceProvider.GetRequiredService<VetKlinikContext>();
        var zeytinId = ctx.EvcilHayvanlar.First(h => h.Ad == "Zeytin").Id;

        using var eskiSifreClient = _factory.IstemciOlustur("emre.celik@vetklinik.com", "123");
        Assert.Equal(HttpStatusCode.Unauthorized, (await eskiSifreClient.GetAsync($"/api/evcilhayvanlar/{zeytinId}/asilar")).StatusCode);

        using var yeniSifreClient = _factory.IstemciOlustur("emre.celik@vetklinik.com", "yeni123");
        Assert.Equal(HttpStatusCode.OK, (await yeniSifreClient.GetAsync($"/api/evcilhayvanlar/{zeytinId}/asilar")).StatusCode);
    }

    [Fact]
    public async Task EvcilHayvanVeRandevuAramaKutulariSonuclariFiltreler()
    {
        var cookies = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        using var client = _factory.IstemciOlustur();
        await GirisYapAsync(client, cookies, "b251210371@sakarya.edu.tr", "sau");

        var (petStatus, petHtml) = await CookieGetAsync(client, cookies, "/EvcilHayvan?q=Pamuk");
        Assert.Equal(HttpStatusCode.OK, petStatus);
        var petDecoded = WebUtility.HtmlDecode(petHtml);
        Assert.Contains("Pamuk", petDecoded);
        Assert.DoesNotContain("Maviş", petDecoded);

        var (randStatus, randHtml) = await CookieGetAsync(client, cookies, "/Randevu?q=Zeytin");
        Assert.Equal(HttpStatusCode.OK, randStatus);
        var randDecoded = WebUtility.HtmlDecode(randHtml);
        Assert.Contains("Zeytin", randDecoded);
        Assert.DoesNotContain("Maviş", randDecoded);
    }

    [Fact]
    public async Task MusaitlikSayfasindaIstemciValidasyonuAktiftir()
    {
        var cookies = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        using var client = _factory.IstemciOlustur();
        await GirisYapAsync(client, cookies, "b251210371@sakarya.edu.tr", "sau");

        using var scope = _factory.Services.CreateScope();
        var ctx = scope.ServiceProvider.GetRequiredService<VetKlinikContext>();
        var vetId = ctx.Veterinerler.First().Id;

        var (status, html) = await CookieGetAsync(client, cookies, $"/Veteriner/Musaitlikler/{vetId}");
        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Contains("data-val=\"true\"", html);
        Assert.Contains("jquery.validate.unobtrusive", html);
    }

    private static async Task GirisYapAsync(HttpClient client, Dictionary<string, string> cookies, string email, string sifre)
    {
        var (_, loginHtml) = await CookieGetAsync(client, cookies, "/Hesap/Giris");
        var tok = AntiforgeryTokenBul(loginHtml);
        var resp = await CookiePostAsync(client, cookies, "/Hesap/Giris", new Dictionary<string, string>
        {
            ["Email"] = email,
            ["Sifre"] = sifre,
            ["__RequestVerificationToken"] = tok
        });
        Assert.Equal(HttpStatusCode.Redirect, resp.StatusCode);
    }

    private static async Task<(HttpStatusCode Status, string Body)> CookieGetAsync(
        HttpClient client,
        Dictionary<string, string> cookies,
        string path)
    {
        using var req = new HttpRequestMessage(HttpMethod.Get, path);
        CerezleriEkle(req, cookies);
        var resp = await client.SendAsync(req);
        CerezleriTopla(resp, cookies);
        return (resp.StatusCode, await resp.Content.ReadAsStringAsync());
    }

    private static async Task<HttpResponseMessage> CookiePostAsync(
        HttpClient client,
        Dictionary<string, string> cookies,
        string path,
        Dictionary<string, string> form)
    {
        using var req = new HttpRequestMessage(HttpMethod.Post, path)
        {
            Content = new FormUrlEncodedContent(form)
        };
        CerezleriEkle(req, cookies);
        var resp = await client.SendAsync(req);
        CerezleriTopla(resp, cookies);
        return resp;
    }

    private static void CerezleriEkle(HttpRequestMessage req, Dictionary<string, string> cookies)
    {
        if (cookies.Count > 0)
        {
            req.Headers.Add("Cookie", string.Join("; ", cookies.Select(kv => $"{kv.Key}={kv.Value}")));
        }
    }

    private static void CerezleriTopla(HttpResponseMessage resp, Dictionary<string, string> cookies)
    {
        if (!resp.Headers.TryGetValues("Set-Cookie", out var degerler)) return;
        foreach (var raw in degerler)
        {
            var ilk = raw.Split(';', 2)[0];
            var esittir = ilk.IndexOf('=');
            if (esittir > 0)
            {
                var ad = ilk[..esittir].Trim();
                var val = ilk[(esittir + 1)..].Trim();
                if (string.IsNullOrEmpty(val))
                    cookies.Remove(ad);
                else
                    cookies[ad] = val;
            }
        }
    }

    private static string AntiforgeryTokenBul(string html)
    {
        var m = Regex.Match(html, @"name=""__RequestVerificationToken""[^>]*value=""([^""]+)""");
        Assert.True(m.Success, "Antiforgery token bulunamadı.");
        return m.Groups[1].Value;
    }
}
