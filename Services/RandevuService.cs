using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.ViewModels;

namespace VetKlinik.Services;

public class RandevuService : IRandevuService
{
    private readonly VetKlinikContext _context;

    public RandevuService(VetKlinikContext context)
    {
        _context = context;
    }

    // Hekimin çalışma saatlerine ve mevcut randevulara göre 30 dk aralıklı boş saatleri çıkarır
    public async Task<(List<UygunSaatSonucViewModel> Sonuclar, IslemSonucu Sonuc)> UygunSaatleriGetirAsync(
        int hizmetId,
        DateOnly tarih,
        int? veterinerId = null,
        int? haricRandevuId = null)
    {
        var hizmet = await _context.Hizmetler
            .AsNoTracking()
            .FirstOrDefaultAsync(h => h.Id == hizmetId);

        if (hizmet == null)
        {
            return (new List<UygunSaatSonucViewModel>(), IslemSonucu.BulunamadiHatasi("Hizmet bulunamadı."));
        }

        if (tarih < DateOnly.FromDateTime(DateTime.Today))
        {
            return (new List<UygunSaatSonucViewModel>(), IslemSonucu.Hata("Geçmiş bir tarih için uygun saat sorgulanamaz."));
        }

        var vetSorgu = _context.Veterinerler
            .AsNoTracking()
            .Include(v => v.Musaitlikler)
            .Where(v => v.VeterinerHizmetler.Any(vh => vh.HizmetId == hizmetId));

        if (veterinerId.HasValue)
        {
            vetSorgu = vetSorgu.Where(v => v.Id == veterinerId.Value);
        }

        var veterinerler = await vetSorgu
            .OrderBy(v => v.AdSoyad)
            .ToListAsync();

        if (!veterinerler.Any())
        {
            return (new List<UygunSaatSonucViewModel>(), IslemSonucu.Tamam());
        }

        var vetIdler = veterinerler.Select(v => v.Id).ToList();
        var gunBaslangic = tarih.ToDateTime(TimeOnly.MinValue);
        var gunBitis = tarih.AddDays(1).ToDateTime(TimeOnly.MinValue);

        var aktifRandevular = await _context.Randevular
            .AsNoTracking()
            .Where(r => vetIdler.Contains(r.VeterinerId)
                && r.TarihSaat >= gunBaslangic
                && r.TarihSaat < gunBitis
                && r.Durum != RandevuDurumu.Reddedildi
                && r.Durum != RandevuDurumu.IptalEdildi
                && (!haricRandevuId.HasValue || r.Id != haricRandevuId.Value))
            .ToListAsync();

        var simdi = DateTime.Now;
        var hizmetSuresi = TimeSpan.FromMinutes(hizmet.SureDakika);
        var adim = TimeSpan.FromMinutes(30);
        var sonuclar = new List<UygunSaatSonucViewModel>();

        foreach (var vet in veterinerler)
        {
            var gunlukMusaitlikler = vet.Musaitlikler
                .Where(m => m.Gun == tarih.DayOfWeek)
                .OrderBy(m => m.BaslangicSaati)
                .ToList();

            if (!gunlukMusaitlikler.Any())
                continue;

            var vetRandevulari = aktifRandevular
                .Where(r => r.VeterinerId == vet.Id)
                .ToList();

            var bosSaatler = new List<string>();

            foreach (var aralik in gunlukMusaitlikler)
            {
                for (var saat = aralik.BaslangicSaati; saat.Add(hizmetSuresi) <= aralik.BitisSaati; saat = saat.Add(adim))
                {
                    var slotBaslangic = tarih.ToDateTime(TimeOnly.FromTimeSpan(saat));
                    if (slotBaslangic <= simdi)
                        continue;

                    var slotBitis = slotBaslangic.AddMinutes(hizmet.SureDakika);
                    bool cakisiyor = vetRandevulari.Any(r => slotBaslangic < r.BitisSaat && slotBitis > r.TarihSaat);

                    if (!cakisiyor)
                    {
                        var etiket = saat.ToString(@"hh\:mm");
                        if (!bosSaatler.Contains(etiket))
                        {
                            bosSaatler.Add(etiket);
                        }
                    }
                }
            }

            if (bosSaatler.Any())
            {
                sonuclar.Add(new UygunSaatSonucViewModel
                {
                    VeterinerId = vet.Id,
                    VeterinerAdSoyad = vet.AdSoyad,
                    UzmanlikAlani = vet.UzmanlikAlani,
                    BosSaatler = bosSaatler
                });
            }
        }

        return (sonuclar, IslemSonucu.Tamam());
    }

    public async Task<(Randevu? Randevu, IslemSonucu Sonuc)> OlusturAsync(
        RandevuOlusturViewModel model,
        string kullaniciId,
        bool adminMi)
    {
        var tarihSaat = DakikayaYuvarla(model.TarihSaat);

        var (_, hizmet, _, sonuc) = await RandevuKurallariniKontrolEtAsync(
            model.EvcilHayvanId,
            model.HizmetId,
            model.VeterinerId,
            tarihSaat,
            kullaniciId,
            adminMi);

        if (!sonuc.Basarili || hizmet == null)
        {
            return (null, sonuc);
        }

        var randevu = new Randevu
        {
            EvcilHayvanId = model.EvcilHayvanId,
            HizmetId = model.HizmetId,
            VeterinerId = model.VeterinerId,
            TarihSaat = tarihSaat,
            SureDakika = hizmet.SureDakika,
            Ucret = hizmet.Ucret,
            Durum = RandevuDurumu.Bekliyor,
            OlusturulmaTarihi = DateTime.Now
        };

        _context.Randevular.Add(randevu);
        await _context.SaveChangesAsync();
        return (randevu, IslemSonucu.Tamam());
    }

    public async Task<(Randevu? Randevu, IslemSonucu Sonuc)> HayvanAdiylaOlusturAsync(
        string hayvanAdi,
        int hizmetId,
        int veterinerId,
        DateTime tarihSaat,
        string kullaniciId,
        bool adminMi)
    {
        if (string.IsNullOrWhiteSpace(hayvanAdi))
        {
            return (null, IslemSonucu.Hata("Evcil hayvan adı belirtilmelidir."));
        }

        var aranan = hayvanAdi.Trim();
        var sorgu = _context.EvcilHayvanlar.AsNoTracking().AsQueryable();
        if (!adminMi)
        {
            sorgu = sorgu.Where(h => h.SahipId == kullaniciId);
        }

        var eslesenler = (await sorgu.ToListAsync())
            .Where(h => string.Equals(h.Ad, aranan, StringComparison.CurrentCultureIgnoreCase))
            .ToList();

        if (!eslesenler.Any())
        {
            return (null, IslemSonucu.BulunamadiHatasi($"'{hayvanAdi}' isimli evcil hayvan bulunamadı."));
        }

        if (eslesenler.Count > 1)
        {
            return (null, IslemSonucu.Hata($"'{hayvanAdi}' isminde birden fazla evcil hayvan bulundu. Lütfen hayvan ID ile işlem yapın."));
        }

        var hayvan = eslesenler[0];

        return await OlusturAsync(new RandevuOlusturViewModel
        {
            EvcilHayvanId = hayvan.Id,
            HizmetId = hizmetId,
            VeterinerId = veterinerId,
            TarihSaat = tarihSaat
        }, kullaniciId, adminMi);
    }

    public async Task<List<Randevu>> ListeleAsync(string kullaniciId, bool adminMi, bool veterinerMi)
    {
        var sorgu = _context.Randevular
            .AsNoTracking()
            .Include(r => r.EvcilHayvan)
                .ThenInclude(h => h!.Sahip)
            .Include(r => r.Veteriner)
            .Include(r => r.Hizmet)
            .AsQueryable();

        if (!adminMi)
        {
            if (veterinerMi)
            {
                sorgu = sorgu.Where(r =>
                    (r.Veteriner != null && r.Veteriner.KullaniciId == kullaniciId) ||
                    (r.EvcilHayvan != null && r.EvcilHayvan.SahipId == kullaniciId));
            }
            else
            {
                sorgu = sorgu.Where(r => r.EvcilHayvan != null && r.EvcilHayvan.SahipId == kullaniciId);
            }
        }

        return await sorgu
            .OrderByDescending(r => r.TarihSaat)
            .ToListAsync();
    }

    public async Task<(Randevu? Randevu, IslemSonucu Sonuc)> DetayGetirAsync(
        int id,
        string kullaniciId,
        bool adminMi,
        bool veterinerMi)
    {
        var randevu = await _context.Randevular
            .AsNoTracking()
            .Include(r => r.EvcilHayvan)
                .ThenInclude(h => h!.Sahip)
            .Include(r => r.Veteriner)
            .Include(r => r.Hizmet)
            .FirstOrDefaultAsync(r => r.Id == id);

        if (randevu == null)
        {
            return (null, IslemSonucu.BulunamadiHatasi("Randevu bulunamadı."));
        }

        if (!ErisimYetkisiVarMi(randevu, kullaniciId, adminMi, veterinerMi))
        {
            return (null, IslemSonucu.YetkiHatasi());
        }

        return (randevu, IslemSonucu.Tamam());
    }

    public async Task<IslemSonucu> GuncelleAsync(
        int id,
        RandevuDuzenleViewModel model,
        string kullaniciId,
        bool adminMi)
    {
        var randevu = await _context.Randevular
            .Include(r => r.EvcilHayvan)
            .FirstOrDefaultAsync(r => r.Id == id);

        if (randevu == null || randevu.EvcilHayvan == null)
        {
            return IslemSonucu.BulunamadiHatasi("Randevu bulunamadı.");
        }

        if (!adminMi && randevu.EvcilHayvan.SahipId != kullaniciId)
        {
            return IslemSonucu.YetkiHatasi();
        }

        if (randevu.Durum != RandevuDurumu.Bekliyor)
        {
            return IslemSonucu.Hata("Yalnızca 'Bekliyor' durumundaki randevular düzenlenebilir.");
        }

        var tarihSaat = DakikayaYuvarla(model.TarihSaat);

        var (_, hizmet, _, sonuc) = await RandevuKurallariniKontrolEtAsync(
            model.EvcilHayvanId,
            model.HizmetId,
            model.VeterinerId,
            tarihSaat,
            kullaniciId,
            adminMi,
            haricRandevuId: id);

        if (!sonuc.Basarili || hizmet == null)
        {
            return sonuc;
        }

        randevu.EvcilHayvanId = model.EvcilHayvanId;
        randevu.HizmetId = model.HizmetId;
        randevu.VeterinerId = model.VeterinerId;
        randevu.TarihSaat = tarihSaat;
        randevu.SureDakika = hizmet.SureDakika;
        randevu.Ucret = hizmet.Ucret;

        await _context.SaveChangesAsync();
        return IslemSonucu.Tamam();
    }

    // Durum akışı: Bekliyor -> Onaylandı veya Reddedildi -> Tamamlandı (ya da İptal)
    public async Task<IslemSonucu> DurumGuncelleAsync(
        int id,
        RandevuDurumu yeniDurum,
        string kullaniciId,
        bool adminMi,
        bool veterinerMi)
    {
        var randevu = await _context.Randevular
            .Include(r => r.EvcilHayvan)
            .Include(r => r.Veteriner)
            .FirstOrDefaultAsync(r => r.Id == id);

        if (randevu == null)
        {
            return IslemSonucu.BulunamadiHatasi("Randevu bulunamadı.");
        }

        bool sahipMi = randevu.EvcilHayvan?.SahipId == kullaniciId;
        bool ilgiliVeterinerMi = veterinerMi && randevu.Veteriner?.KullaniciId == kullaniciId;

        if (!adminMi && !sahipMi && !ilgiliVeterinerMi)
        {
            return IslemSonucu.YetkiHatasi();
        }

        switch (yeniDurum)
        {
            case RandevuDurumu.Onaylandi:
            case RandevuDurumu.Reddedildi:
                if (!adminMi && !ilgiliVeterinerMi)
                    return IslemSonucu.YetkiHatasi();
                if (randevu.Durum != RandevuDurumu.Bekliyor)
                    return IslemSonucu.Hata("Yalnızca bekleyen randevular onaylanabilir veya reddedilebilir.");
                break;

            case RandevuDurumu.IptalEdildi:
                if (!adminMi && !sahipMi)
                    return IslemSonucu.YetkiHatasi();
                if (!adminMi && randevu.TarihSaat <= DateTime.Now)
                    return IslemSonucu.Hata("Tarihi geçmiş randevular iptal edilemez.");
                if (randevu.Durum != RandevuDurumu.Bekliyor && randevu.Durum != RandevuDurumu.Onaylandi)
                    return IslemSonucu.Hata("Yalnızca bekleyen veya onaylanmış randevular iptal edilebilir.");
                break;

            case RandevuDurumu.Tamamlandi:
                if (!adminMi && !ilgiliVeterinerMi)
                    return IslemSonucu.YetkiHatasi();
                if (randevu.Durum != RandevuDurumu.Onaylandi)
                    return IslemSonucu.Hata("Yalnızca onaylanmış randevular tamamlandı olarak işaretlenebilir.");
                break;

            default:
                return IslemSonucu.Hata("Geçersiz randevu durumu.");
        }

        randevu.Durum = yeniDurum;
        await _context.SaveChangesAsync();
        return IslemSonucu.Tamam();
    }

    public async Task<IslemSonucu> MuayeneNotuKaydetAsync(
        int id,
        string muayeneNotu,
        string kullaniciId,
        bool adminMi,
        bool veterinerMi)
    {
        if (string.IsNullOrWhiteSpace(muayeneNotu))
        {
            return IslemSonucu.Hata("Muayene notu boş bırakılamaz.");
        }

        var temizNot = muayeneNotu.Trim();
        if (temizNot.Length > 1000)
        {
            return IslemSonucu.Hata("Muayene notu en fazla 1000 karakter olabilir.");
        }

        var randevu = await _context.Randevular
            .Include(r => r.Veteriner)
            .FirstOrDefaultAsync(r => r.Id == id);

        if (randevu == null)
        {
            return IslemSonucu.BulunamadiHatasi("Randevu bulunamadı.");
        }

        bool ilgiliVeterinerMi = veterinerMi && randevu.Veteriner?.KullaniciId == kullaniciId;
        if (!adminMi && !ilgiliVeterinerMi)
        {
            return IslemSonucu.YetkiHatasi();
        }

        if (randevu.Durum != RandevuDurumu.Onaylandi && randevu.Durum != RandevuDurumu.Tamamlandi)
        {
            return IslemSonucu.Hata("Muayene notu yalnızca onaylanmış veya tamamlanmış randevulara girilebilir.");
        }

        randevu.MuayeneNotu = temizNot;
        randevu.Durum = RandevuDurumu.Tamamlandi;

        await _context.SaveChangesAsync();
        return IslemSonucu.Tamam();
    }

    public async Task<IslemSonucu> SilAsync(int id, string kullaniciId, bool adminMi)
    {
        var randevu = await _context.Randevular
            .Include(r => r.EvcilHayvan)
            .FirstOrDefaultAsync(r => r.Id == id);

        if (randevu == null)
        {
            return IslemSonucu.BulunamadiHatasi("Randevu bulunamadı.");
        }

        if (!adminMi && randevu.EvcilHayvan?.SahipId != kullaniciId)
        {
            return IslemSonucu.YetkiHatasi();
        }

        if (!adminMi && (randevu.Durum == RandevuDurumu.Onaylandi || randevu.Durum == RandevuDurumu.Tamamlandi))
        {
            return IslemSonucu.Hata("Onaylanmış veya tamamlanmış randevular silinemez; gerekirse iptal edebilirsiniz.");
        }

        _context.Randevular.Remove(randevu);
        await _context.SaveChangesAsync();
        return IslemSonucu.Tamam();
    }

    // Onaylı ve tamamlanan randevular üzerinden hizmet bazlı randevu sayısı ve ciro raporu
    public async Task<List<HizmetCiroRaporuViewModel>> HizmetCiroRaporuGetirAsync()
    {
        var randevular = await _context.Randevular
            .AsNoTracking()
            .Include(r => r.Hizmet)
            .Where(r => r.Durum == RandevuDurumu.Onaylandi || r.Durum == RandevuDurumu.Tamamlandi)
            .ToListAsync();

        return randevular
            .GroupBy(r => new { r.HizmetId, Ad = r.Hizmet?.Ad ?? "Bilinmeyen Hizmet" })
            .Select(g => new HizmetCiroRaporuViewModel
            {
                HizmetId = g.Key.HizmetId,
                HizmetAdi = g.Key.Ad,
                RandevuSayisi = g.Count(),
                ToplamCiro = g.Sum(r => r.Ucret)
            })
            .OrderByDescending(x => x.ToplamCiro)
            .ThenByDescending(x => x.RandevuSayisi)
            .ToList();
    }

    private async Task<(EvcilHayvan? Hayvan, Hizmet? Hizmet, Veteriner? Veteriner, IslemSonucu Sonuc)>
        RandevuKurallariniKontrolEtAsync(
            int evcilHayvanId,
            int hizmetId,
            int veterinerId,
            DateTime tarihSaat,
            string kullaniciId,
            bool adminMi,
            int? haricRandevuId = null)
    {
        if (tarihSaat <= DateTime.Now)
        {
            return (null, null, null, IslemSonucu.Hata("Geçmiş bir tarih ve saat için randevu oluşturulamaz."));
        }

        var hayvan = await _context.EvcilHayvanlar.FindAsync(evcilHayvanId);
        if (hayvan == null)
        {
            return (null, null, null, IslemSonucu.BulunamadiHatasi("Evcil hayvan bulunamadı."));
        }

        if (!adminMi && hayvan.SahipId != kullaniciId)
        {
            return (null, null, null, IslemSonucu.YetkiHatasi());
        }

        var hizmet = await _context.Hizmetler.FindAsync(hizmetId);
        if (hizmet == null)
        {
            return (null, null, null, IslemSonucu.BulunamadiHatasi("Hizmet bulunamadı."));
        }

        var veteriner = await _context.Veterinerler
            .Include(v => v.VeterinerHizmetler)
            .Include(v => v.Musaitlikler)
            .FirstOrDefaultAsync(v => v.Id == veterinerId);

        if (veteriner == null)
        {
            return (null, null, null, IslemSonucu.BulunamadiHatasi("Veteriner hekim bulunamadı."));
        }

        if (!veteriner.VeterinerHizmetler.Any(vh => vh.HizmetId == hizmetId))
        {
            return (null, null, null, IslemSonucu.Hata($"{veteriner.AdSoyad} seçilen '{hizmet.Ad}' hizmetini vermemektedir."));
        }

        var bitisTarihSaat = tarihSaat.AddMinutes(hizmet.SureDakika);
        if (bitisTarihSaat.Date != tarihSaat.Date)
        {
            return (null, null, null, IslemSonucu.Hata("Randevu süresi gün bitimini aşamaz."));
        }

        var basSaat = tarihSaat.TimeOfDay;
        var bitSaat = bitisTarihSaat.TimeOfDay;
        bool musait = veteriner.Musaitlikler.Any(m =>
            m.Gun == tarihSaat.DayOfWeek &&
            basSaat >= m.BaslangicSaati &&
            bitSaat <= m.BitisSaati);

        if (!musait)
        {
            return (null, null, null, IslemSonucu.Hata(
                $"{veteriner.AdSoyad}, {GunYardimcisi.TurkceAd(tarihSaat.DayOfWeek)} günü {basSaat.ToString(@"hh\:mm")} - {bitSaat.ToString(@"hh\:mm")} saatleri arasında müsait değildir."));
        }

        // Hizmet süresini hesaba katarak hem hekim hem hayvan için saat çakışması kontrolü
        var gunBas = tarihSaat.Date;
        var gunSon = gunBas.AddDays(1);

        var vetGunRandevulari = await _context.Randevular
            .AsNoTracking()
            .Where(r => r.VeterinerId == veterinerId
                && r.TarihSaat >= gunBas
                && r.TarihSaat < gunSon
                && r.Durum != RandevuDurumu.Reddedildi
                && r.Durum != RandevuDurumu.IptalEdildi
                && (!haricRandevuId.HasValue || r.Id != haricRandevuId.Value))
            .ToListAsync();

        var vetCakisma = vetGunRandevulari.FirstOrDefault(r => tarihSaat < r.BitisSaat && bitisTarihSaat > r.TarihSaat);
        if (vetCakisma != null)
        {
            return (null, null, null, IslemSonucu.Hata(
                $"{veteriner.AdSoyad} için {vetCakisma.TarihSaat:HH:mm} - {vetCakisma.BitisSaat:HH:mm} arasında başka bir randevu bulunmaktadır."));
        }

        var hayvanGunRandevulari = await _context.Randevular
            .AsNoTracking()
            .Where(r => r.EvcilHayvanId == evcilHayvanId
                && r.TarihSaat >= gunBas
                && r.TarihSaat < gunSon
                && r.Durum != RandevuDurumu.Reddedildi
                && r.Durum != RandevuDurumu.IptalEdildi
                && (!haricRandevuId.HasValue || r.Id != haricRandevuId.Value))
            .ToListAsync();

        var hayvanCakisma = hayvanGunRandevulari.FirstOrDefault(r => tarihSaat < r.BitisSaat && bitisTarihSaat > r.TarihSaat);
        if (hayvanCakisma != null)
        {
            return (null, null, null, IslemSonucu.Hata(
                $"{hayvan.Ad} için {hayvanCakisma.TarihSaat:HH:mm} - {hayvanCakisma.BitisSaat:HH:mm} arasında zaten bir randevu bulunmaktadır."));
        }

        return (hayvan, hizmet, veteriner, IslemSonucu.Tamam());
    }

    private static DateTime DakikayaYuvarla(DateTime dt) =>
        new(dt.Year, dt.Month, dt.Day, dt.Hour, dt.Minute, 0, dt.Kind);

    private static bool ErisimYetkisiVarMi(Randevu randevu, string kullaniciId, bool adminMi, bool veterinerMi)
    {
        if (adminMi)
            return true;

        if (randevu.EvcilHayvan?.SahipId == kullaniciId)
            return true;

        if (veterinerMi && randevu.Veteriner?.KullaniciId == kullaniciId)
            return true;

        return false;
    }
}
