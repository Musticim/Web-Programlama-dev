using System.Net;
using System.Text.RegularExpressions;
using Microsoft.Extensions.DependencyInjection;
using VetKlinik.Data;
using Xunit;

namespace VetKlinik.Tests;

public class HizliRandevuVeKullanicilarTests : IClassFixture<VetKlinikWebFactory>
{
    private readonly VetKlinikWebFactory _factory;

    public HizliRandevuVeKullanicilarTests(VetKlinikWebFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task HizliRandevu_GecerliHayvanVeHizmetIleAcildigindaSeciliGelir()
    {
        int tarcinId;
        int asiHizmetId;
        using (var scope = _factory.Services.CreateScope())
        {
            var ctx = scope.ServiceProvider.GetRequiredService<VetKlinikContext>();
            tarcinId = ctx.EvcilHayvanlar.First(h => h.Ad == "Tarçın").Id;
            asiHizmetId = ctx.Hizmetler.First(h => h.Ad.Contains("Aşı")).Id;
        }

        var cookies = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        using var client = _factory.IstemciOlustur();
        await GirisYapAsync(client, cookies, "zeynep.demir@vetklinik.com", "123");

        var (status, html, _) = await CookieGetAsync(
            client,
            cookies,
            $"/Randevu/Al?evcilHayvanId={tarcinId}&hizmetId={asiHizmetId}");

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Matches(
            new Regex($@"<option[^>]*selected=""selected""[^>]*value=""{tarcinId}""|<option[^>]*value=""{tarcinId}""[^>]*selected=""selected"""),
            html);
        Assert.Matches(
            new Regex($@"<option[^>]*selected=""selected""[^>]*value=""{asiHizmetId}""|<option[^>]*value=""{asiHizmetId}""[^>]*selected=""selected"""),
            html);
    }

    [Fact]
    public async Task HizliRandevu_BaskaKullanicininHayvaniOnSecilemez()
    {
        int zeytinId;
        using (var scope = _factory.Services.CreateScope())
        {
            var ctx = scope.ServiceProvider.GetRequiredService<VetKlinikContext>();
            zeytinId = ctx.EvcilHayvanlar.First(h => h.Ad == "Zeytin").Id;
        }

        var cookies = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        using var client = _factory.IstemciOlustur();
        await GirisYapAsync(client, cookies, "zeynep.demir@vetklinik.com", "123");

        var (status, html, _) = await CookieGetAsync(client, cookies, $"/Randevu/Al?evcilHayvanId={zeytinId}");

        Assert.Equal(HttpStatusCode.OK, status);
        var hayvanSelect = Regex.Match(html, @"id=""EvcilHayvanId""[\s\S]*?</select>").Value;
        Assert.False(string.IsNullOrEmpty(hayvanSelect));
        Assert.DoesNotContain($@"value=""{zeytinId}""", hayvanSelect);
        Assert.DoesNotContain(@"selected=""selected""", html);
    }

    [Fact]
    public async Task Admin_KullanicilarSayfasiListelerVeRolAramaIleFiltreler()
    {
        int ayseRandevuSayisi;
        using (var scope = _factory.Services.CreateScope())
        {
            var ctx = scope.ServiceProvider.GetRequiredService<VetKlinikContext>();
            ayseRandevuSayisi = ctx.Randevular.Count(r => r.Veteriner != null && r.Veteriner.AdSoyad == "Dr. Ayşe Yılmaz");
        }
        Assert.True(ayseRandevuSayisi > 0);

        var cookies = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        using var client = _factory.IstemciOlustur();
        await GirisYapAsync(client, cookies, "b251210371@sakarya.edu.tr", "sau");

        var (tumStatus, tumHtmlRaw, _) = await CookieGetAsync(client, cookies, "/Admin/Kullanicilar");
        Assert.Equal(HttpStatusCode.OK, tumStatus);
        var tumHtml = WebUtility.HtmlDecode(tumHtmlRaw);
        Assert.Contains("b251210371@sakarya.edu.tr", tumHtml);
        Assert.Contains("Zeynep Demir", tumHtml);
        Assert.Contains("Emre Çelik", tumHtml);

        var (uyeStatus, uyeHtmlRaw, _) = await CookieGetAsync(client, cookies, "/Admin/Kullanicilar?rol=Uye");
        Assert.Equal(HttpStatusCode.OK, uyeStatus);
        var uyeHtml = WebUtility.HtmlDecode(uyeHtmlRaw);
        Assert.Contains("Zeynep Demir", uyeHtml);
        Assert.Contains("Emre Çelik", uyeHtml);
        Assert.DoesNotContain("b251210371@sakarya.edu.tr", uyeHtml);

        var (vetStatus, vetHtmlRaw, _) = await CookieGetAsync(client, cookies, "/Admin/Kullanicilar?rol=Veteriner");
        Assert.Equal(HttpStatusCode.OK, vetStatus);
        var vetHtml = WebUtility.HtmlDecode(vetHtmlRaw);
        var ayseSatir = Regex.Match(vetHtml, @"<tr>[\s\S]*?Dr\. Ayşe Yılmaz[\s\S]*?</tr>").Value;
        Assert.False(string.IsNullOrEmpty(ayseSatir));
        Assert.Contains($@"<td class=""text-center"">{ayseRandevuSayisi}</td>", ayseSatir);

        var (araStatus, araHtmlRaw, _) = await CookieGetAsync(client, cookies, "/Admin/Kullanicilar?q=Zeynep");
        Assert.Equal(HttpStatusCode.OK, araStatus);
        var araHtml = WebUtility.HtmlDecode(araHtmlRaw);
        Assert.Contains("Zeynep Demir", araHtml);
        Assert.DoesNotContain("Emre Çelik", araHtml);
    }

    [Fact]
    public async Task Uye_AdminKullanicilarSayfasinaErisemez()
    {
        var cookies = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        using var client = _factory.IstemciOlustur();
        await GirisYapAsync(client, cookies, "zeynep.demir@vetklinik.com", "123");

        var (status, _, location) = await CookieGetAsync(client, cookies, "/Admin/Kullanicilar");

        Assert.Equal(HttpStatusCode.Redirect, status);
        Assert.Contains("/Hesap/ErisimEngellendi", location ?? string.Empty);
    }

    [Fact]
    public async Task Veteriner_RandevuAlSayfasinaErisemez()
    {
        var cookies = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        using var client = _factory.IstemciOlustur();
        await GirisYapAsync(client, cookies, "ayse.yilmaz@vetklinik.com", "123");

        var (status, _, location) = await CookieGetAsync(client, cookies, "/Randevu/Al");

        Assert.Equal(HttpStatusCode.Redirect, status);
        Assert.Contains("/Hesap/ErisimEngellendi", location ?? string.Empty);
    }

    [Fact]
    public async Task Veteriner_EvcilHayvanListeVeEkleSayfasinaErisemez()
    {
        var cookies = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        using var client = _factory.IstemciOlustur();
        await GirisYapAsync(client, cookies, "ayse.yilmaz@vetklinik.com", "123");

        var (listeStatus, _, listeLocation) = await CookieGetAsync(client, cookies, "/EvcilHayvan");
        Assert.Equal(HttpStatusCode.Redirect, listeStatus);
        Assert.Contains("/Hesap/ErisimEngellendi", listeLocation ?? string.Empty);

        var (ekleStatus, _, ekleLocation) = await CookieGetAsync(client, cookies, "/EvcilHayvan/Ekle");
        Assert.Equal(HttpStatusCode.Redirect, ekleStatus);
        Assert.Contains("/Hesap/ErisimEngellendi", ekleLocation ?? string.Empty);
    }

    private static async Task GirisYapAsync(HttpClient client, Dictionary<string, string> cookies, string email, string sifre)
    {
        var (_, loginHtml, _) = await CookieGetAsync(client, cookies, "/Hesap/Giris");
        var m = Regex.Match(loginHtml, @"name=""__RequestVerificationToken""[^>]*value=""([^""]+)""");
        Assert.True(m.Success, "Antiforgery token bulunamadı.");

        var resp = await CookiePostAsync(client, cookies, "/Hesap/Giris", new Dictionary<string, string>
        {
            ["Email"] = email,
            ["Sifre"] = sifre,
            ["__RequestVerificationToken"] = m.Groups[1].Value
        });
        Assert.Equal(HttpStatusCode.Redirect, resp.StatusCode);
    }

    private static async Task<(HttpStatusCode Status, string Body, string? Location)> CookieGetAsync(
        HttpClient client,
        Dictionary<string, string> cookies,
        string path)
    {
        using var req = new HttpRequestMessage(HttpMethod.Get, path);
        if (cookies.Count > 0)
        {
            req.Headers.Add("Cookie", string.Join("; ", cookies.Select(kv => $"{kv.Key}={kv.Value}")));
        }

        var resp = await client.SendAsync(req);
        CerezleriTopla(resp, cookies);
        return (resp.StatusCode, await resp.Content.ReadAsStringAsync(), resp.Headers.Location?.ToString());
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
        if (cookies.Count > 0)
        {
            req.Headers.Add("Cookie", string.Join("; ", cookies.Select(kv => $"{kv.Key}={kv.Value}")));
        }

        var resp = await client.SendAsync(req);
        CerezleriTopla(resp, cookies);
        return resp;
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
}
