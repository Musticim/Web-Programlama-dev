using System.ComponentModel;
using System.Globalization;
using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Text.Json;
using ModelContextProtocol.Server;
using VetKlinik.Models;
using VetKlinik.Services;
using VetKlinik.ViewModels;

namespace VetKlinik.Mcp;

// Yapay zekâ istemcilerinin çağırabileceği MCP araçları (MVC ve API ile aynı servisleri kullanır)
[McpServerToolType]
public class VetKlinikMcpTools
{
    private static readonly JsonSerializerOptions JsonAyarlari = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly IHizmetService _hizmetService;
    private readonly IEvcilHayvanService _evcilHayvanService;
    private readonly IRandevuService _randevuService;
    private readonly IAsiService _asiService;

    public VetKlinikMcpTools(
        IHttpContextAccessor httpContextAccessor,
        IHizmetService hizmetService,
        IEvcilHayvanService evcilHayvanService,
        IRandevuService randevuService,
        IAsiService asiService)
    {
        _httpContextAccessor = httpContextAccessor;
        _hizmetService = hizmetService;
        _evcilHayvanService = evcilHayvanService;
        _randevuService = randevuService;
        _asiService = asiService;
    }

    [McpServerTool(Name = "evcil_hayvanlarim")]
    [Description("Oturum açmış kullanıcının kayıtlı evcil hayvanlarını (ve Admin ise tüm hayvanları) ID, ad, tür ve sahip bilgisiyle listeler.")]
    public async Task<string> EvcilHayvanlarimAsync()
    {
        if (!KullaniciBilgisiAl(out var kullaniciId, out var adminMi))
        {
            return YetkisizJson();
        }

        var liste = await _evcilHayvanService.ListeleAsync(kullaniciId, adminMi);
        return JsonSerializer.Serialize(new
        {
            basarili = true,
            toplam = liste.Count,
            evcilHayvanlar = liste.Select(h => new
            {
                h.Id,
                h.Ad,
                h.Tur,
                h.Irk,
                h.Kilo,
                dogumTarihi = h.DogumTarihi.ToString("yyyy-MM-dd"),
                asiSayisi = h.Asilar.Count,
                sahipAdSoyad = h.Sahip?.AdSoyad
            })
        }, JsonAyarlari);
    }

    [McpServerTool(Name = "hizmetleri_listele")]
    [Description("Klinikte sunulan tüm veteriner hizmetlerini, sürelerini ve ücretlerini listeler.")]
    public async Task<string> HizmetleriListeleAsync()
    {
        if (!KullaniciBilgisiAl(out _, out _))
        {
            return YetkisizJson();
        }

        var hizmetler = await _hizmetService.TumunuGetirAsync();
        return JsonSerializer.Serialize(new
        {
            basarili = true,
            toplam = hizmetler.Count,
            hizmetler = hizmetler.Select(h => new
            {
                h.Id,
                h.Ad,
                h.Aciklama,
                h.SureDakika,
                h.Ucret
            })
        }, JsonAyarlari);
    }

    [McpServerTool(Name = "uygun_saatler")]
    [Description("Seçilen hizmet ve tarih (YYYY-MM-DD) için uygun veteriner hekimleri ve boş randevu saatlerini listeler.")]
    public async Task<string> UygunSaatlerAsync(
        [Description("Hizmet ID değeri (ör: 1)")] int hizmetId,
        [Description("Randevu tarihi, YYYY-MM-DD formatında (ör: 2026-12-16)")] string tarih,
        [Description("İsteğe bağlı veteriner ID filtresi")] int? veterinerId = null)
    {
        if (!KullaniciBilgisiAl(out _, out _))
        {
            return YetkisizJson();
        }

        if (!DateOnly.TryParseExact(tarih, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var seciliTarih))
        {
            return JsonSerializer.Serialize(new
            {
                basarili = false,
                hata = "Tarih YYYY-MM-DD formatında olmalıdır (ör: 2026-12-16)."
            }, JsonAyarlari);
        }

        var (sonuclar, sonuc) = await _randevuService.UygunSaatleriGetirAsync(hizmetId, seciliTarih, veterinerId);
        if (!sonuc.Basarili)
        {
            return JsonSerializer.Serialize(new
            {
                basarili = false,
                hata = sonuc.HataMesaji
            }, JsonAyarlari);
        }

        return JsonSerializer.Serialize(new
        {
            basarili = true,
            tarih = seciliTarih.ToString("yyyy-MM-dd"),
            hizmetId,
            uygunHekimler = sonuclar
        }, JsonAyarlari);
    }

    [McpServerTool(Name = "asi_takvimi")]
    [Description("Oturum açmış kullanıcının belirttiği evcil hayvanın geçmiş, gecikmiş ve gelecek aşı kayıtlarını (hayvan adı veya ID ile) getirir.")]
    public async Task<string> AsiTakvimiAsync(
        [Description("Evcil hayvanın adı (ör: Pamuk)")] string? hayvanAdi = null,
        [Description("İsteğe bağlı evcil hayvan ID değeri (aynı isimde birden fazla hayvan varsa önerilir)")] int? evcilHayvanId = null)
    {
        if (!KullaniciBilgisiAl(out var kullaniciId, out var adminMi))
        {
            return YetkisizJson();
        }

        EvcilHayvan? hayvan;
        List<AsiKaydi> asilar;
        IslemSonucu sonuc;

        if (evcilHayvanId.HasValue)
        {
            (hayvan, asilar, sonuc) = await _asiService.HayvaninAsilariniGetirAsync(evcilHayvanId.Value, kullaniciId, adminMi);
        }
        else if (!string.IsNullOrWhiteSpace(hayvanAdi))
        {
            (hayvan, asilar, sonuc) = await _asiService.HayvanAdiylaAsiTakvimiGetirAsync(hayvanAdi, kullaniciId, adminMi);
        }
        else
        {
            return JsonSerializer.Serialize(new
            {
                basarili = false,
                hata = "Lütfen hayvanAdi veya evcilHayvanId belirtin."
            }, JsonAyarlari);
        }

        if (!sonuc.Basarili || hayvan == null)
        {
            return JsonSerializer.Serialize(new
            {
                basarili = false,
                hata = sonuc.HataMesaji ?? "Aşı takvimi getirilemedi."
            }, JsonAyarlari);
        }

        var bugun = DateOnly.FromDateTime(DateTime.Today);
        var otuzGunSonra = bugun.AddDays(30);

        string AsiDurumu(AsiKaydi a)
        {
            if (!a.SonrakiDozTarihi.HasValue) return "Tek Doz";
            if (a.SonrakiDozTarihi.Value < bugun) return "Gecikmiş";
            if (a.SonrakiDozTarihi.Value <= otuzGunSonra) return "Yaklaşıyor";
            return "Planlı";
        }

        var tumAsilar = asilar.Select(a => new
        {
            a.Id,
            a.AsiAdi,
            yapildigiTarih = a.YapildigiTarih.ToString("yyyy-MM-dd"),
            sonrakiDozTarihi = a.SonrakiDozTarihi?.ToString("yyyy-MM-dd"),
            a.Notlar,
            durum = AsiDurumu(a)
        }).ToList();

        var gecikmisAsilar = asilar
            .Where(a => a.SonrakiDozTarihi.HasValue && a.SonrakiDozTarihi.Value < bugun)
            .OrderBy(a => a.SonrakiDozTarihi)
            .Select(a => new
            {
                a.Id,
                a.AsiAdi,
                yapildigiTarih = a.YapildigiTarih.ToString("yyyy-MM-dd"),
                sonrakiDozTarihi = a.SonrakiDozTarihi?.ToString("yyyy-MM-dd"),
                durum = "Gecikmiş"
            }).ToList();

        var gelecekAsilar = asilar
            .Where(a => a.SonrakiDozTarihi.HasValue && a.SonrakiDozTarihi.Value >= bugun)
            .OrderBy(a => a.SonrakiDozTarihi)
            .Select(a => new
            {
                a.Id,
                a.AsiAdi,
                yapildigiTarih = a.YapildigiTarih.ToString("yyyy-MM-dd"),
                sonrakiDozTarihi = a.SonrakiDozTarihi?.ToString("yyyy-MM-dd"),
                durum = AsiDurumu(a)
            }).ToList();

        return JsonSerializer.Serialize(new
        {
            basarili = true,
            hayvan = new
            {
                hayvan.Id,
                hayvan.Ad,
                hayvan.Tur,
                hayvan.Irk
            },
            toplamAsiSayisi = tumAsilar.Count,
            birSonrakiAsi = gelecekAsilar.FirstOrDefault(),
            gecikmisAsilar,
            gelecekAsilar,
            tumAsilar
        }, JsonAyarlari);
    }

    [McpServerTool(Name = "randevu_olustur")]
    [Description("Kullanıcının kendi evcil hayvanı için (hayvan adı veya ID ile) 'Bekliyor' durumunda yeni bir randevu oluşturur; saat veya müsaitlik çakışması varsa nedenini açıklar.")]
    public async Task<string> RandevuOlusturAsync(
        [Description("Hizmet ID değeri")] int hizmetId,
        [Description("Veteriner hekim ID değeri")] int veterinerId,
        [Description("Randevu tarih ve saati, YYYY-MM-DDTHH:mm formatında (ör: 2026-12-16T14:00)")] string tarihSaat,
        [Description("Evcil hayvanın adı (ör: Pamuk)")] string? hayvanAdi = null,
        [Description("İsteğe bağlı evcil hayvan ID değeri (aynı isimde birden fazla hayvan varsa önerilir)")] int? evcilHayvanId = null)
    {
        if (!KullaniciBilgisiAl(out var kullaniciId, out var adminMi))
        {
            return YetkisizJson();
        }

        if (!adminMi && (_httpContextAccessor.HttpContext?.User?.IsInRole(Roller.Veteriner) ?? false))
        {
            return JsonSerializer.Serialize(new
            {
                basarili = false,
                hata = "Veteriner hekim hesapları üzerinden randevu oluşturulamaz."
            }, JsonAyarlari);
        }

        string[] formatlar = ["yyyy-MM-ddTHH:mm", "yyyy-MM-dd HH:mm", "yyyy-MM-ddTHH:mm:ss"];
        if (!DateTime.TryParseExact(tarihSaat?.Trim(), formatlar, CultureInfo.InvariantCulture, DateTimeStyles.None, out var seciliTarihSaat))
        {
            return JsonSerializer.Serialize(new
            {
                basarili = false,
                hata = "Tarih ve saat YYYY-MM-DDTHH:mm formatında olmalıdır (ör: 2026-12-16T14:00)."
            }, JsonAyarlari);
        }

        Randevu? randevu;
        IslemSonucu sonuc;

        if (evcilHayvanId.HasValue)
        {
            (randevu, sonuc) = await _randevuService.OlusturAsync(new RandevuOlusturViewModel
            {
                EvcilHayvanId = evcilHayvanId.Value,
                HizmetId = hizmetId,
                VeterinerId = veterinerId,
                TarihSaat = seciliTarihSaat
            }, kullaniciId, adminMi);
        }
        else if (!string.IsNullOrWhiteSpace(hayvanAdi))
        {
            (randevu, sonuc) = await _randevuService.HayvanAdiylaOlusturAsync(
                hayvanAdi,
                hizmetId,
                veterinerId,
                seciliTarihSaat,
                kullaniciId,
                adminMi);
        }
        else
        {
            return JsonSerializer.Serialize(new
            {
                basarili = false,
                hata = "Lütfen hayvanAdi veya evcilHayvanId belirtin."
            }, JsonAyarlari);
        }

        if (!sonuc.Basarili || randevu == null)
        {
            return JsonSerializer.Serialize(new
            {
                basarili = false,
                hata = sonuc.HataMesaji ?? "Randevu oluşturulamadı."
            }, JsonAyarlari);
        }

        var gosterilecekHayvanAdi = hayvanAdi?.Trim();
        if (string.IsNullOrWhiteSpace(gosterilecekHayvanAdi))
        {
            var (hayvanBilgi, _) = await _evcilHayvanService.DetayGetirAsync(randevu.EvcilHayvanId, kullaniciId, adminMi);
            gosterilecekHayvanAdi = hayvanBilgi?.Ad;
        }

        return JsonSerializer.Serialize(new
        {
            basarili = true,
            mesaj = "Randevu 'Bekliyor' durumunda oluşturuldu.",
            randevu = new
            {
                randevu.Id,
                randevu.EvcilHayvanId,
                hayvanAdi = gosterilecekHayvanAdi,
                randevu.HizmetId,
                randevu.VeterinerId,
                tarihSaat = randevu.TarihSaat.ToString("yyyy-MM-ddTHH:mm"),
                randevu.SureDakika,
                randevu.Ucret,
                durum = "Bekliyor"
            }
        }, JsonAyarlari);
    }

    private bool KullaniciBilgisiAl(out string kullaniciId, out bool adminMi)
    {
        var user = _httpContextAccessor.HttpContext?.User;
        kullaniciId = user?.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        adminMi = user?.IsInRole(Roller.Admin) ?? false;
        return !string.IsNullOrEmpty(kullaniciId);
    }

    private static string YetkisizJson() =>
        JsonSerializer.Serialize(new
        {
            basarili = false,
            hata = "Bu aracı kullanmak için geçerli bir kullanıcı oturumu gereklidir."
        }, JsonAyarlari);
}
