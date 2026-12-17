# VetKlinik - Veteriner Kliniği Randevu ve Hasta Takip Sistemi

- **Öğrenci No:** B251210371
- **Adı Soyadı:** Mustafa Abanoz
- **Ders Grubu:** 1. Öğretim B Grubu
- **GitHub Bağlantısı:** https://github.com/Musticim/Web-Programlama-dev

## Proje Hakkında

Bu proje, Web Programlama dersi dönem projesi kapsamında ASP.NET Core MVC (.NET 10) kullanılarak geliştirilen bir Veteriner Kliniği Randevu ve Hasta Takip Sistemidir.

Uygulama üzerinden klinik ve hizmet tanımları, veteriner hekimlerin uzmanlık alanları ve çalışma saatleri, hayvan sahiplerinin evcil hayvan ve aşı kayıtları ile çakışma kontrollü randevu süreçleri yönetilebilmektedir. Ayrıca sistemdeki temel işlevlerin dışarıdan erişilebilmesi için DTO tabanlı REST API uçları ve Model Context Protocol (MCP) sunucusu projeye dahil edilmiştir.

Üyeler ana sayfada ve evcil hayvan listesinde yaklaşan / gecikmiş aşı hatırlatmalarını görür, hasta kartı veya hatırlatıcı kartı üzerinden ilgili hayvan ve hizmet ön seçili olacak şekilde hızlı randevu alabilir, `/Hesap/Profil` üzerinden ad-soyad, telefon ve şifrelerini güncelleyebilir, evcil hayvan ve randevu listelerinde arama yapabilirler. Ana sayfadaki hekim filtresi ve Admin panelindeki ciro özeti, REST API uçlarını (`/api/veterinerler`, `/api/raporlar/hizmet-ciro`) JavaScript `fetch` ile kullanarak sayfa yenilenmeden güncellenir.

### Kullanılan Teknolojiler

- ASP.NET Core MVC (.NET 10 LTS)
- Entity Framework Core (Code First, Migration) ve LINQ
- SQLite
- ASP.NET Core Identity (Rol bazlı yetkilendirme: `Admin`, `Veteriner`, `Uye`)
- Bootstrap 5, HTML5, CSS3, JavaScript, jQuery
- ModelContextProtocol.AspNetCore (MCP Sunucusu)
- xUnit (Birim ve entegrasyon testleri)

## Kurulum ve Çalıştırma

1. .NET 10 SDK kurulu olmalıdır.
2. Proje klasöründe `dotnet restore` ve ardından `dotnet run` komutları çalıştırılır.
3. İlk çalıştırmada SQLite veritabanı (`vetklinik.db`) migration'lar ile otomatik oluşturulur; roller, admin hesabı ve örnek veriler eklenir.

Veritabanı dosyası ve yüklenen fotoğraflar `.gitignore` ile depo dışında tutulur; depoda bağlantı şifresi veya API anahtarı bulunmaz.

## Test Hesapları

| Rol | E-posta | Şifre |
| :--- | :--- | :--- |
| Admin | `b251210371@sakarya.edu.tr` | `sau` |
| Veteriner | `ayse.yilmaz@vetklinik.com` | `123` |
| Veteriner | `mehmet.kaya@vetklinik.com` | `123` |
| Veteriner | `selin.arslan@vetklinik.com` | `123` |
| Üye | `zeynep.demir@vetklinik.com` | `123` |
| Üye | `emre.celik@vetklinik.com` | `123` |

## Rol ve Yetki Matrisi

| Rol | Ana Sayfa & İletişim | Evcil Hayvan & Aşı | Randevu İşlemleri | Yönetim / Hekim Paneli | API & MCP Erişimi |
| :--- | :--- | :--- | :--- | :--- | :--- |
| **Ziyaretçi** | Ana sayfa, hizmetler, hekimler, klinik haritası | Erişim yok | Erişim yok | Erişim yok | Herkese açık `GET /api/veterinerler`, `uygun-saatler` |
| **Üye (Hayvan Sahibi)** | Aşı hatırlatıcı kartı + profil güncelleme | Kendi hayvanlarını ve aşılarını CRUD (başka üyeye 403/engelli) | Kendi hayvanına randevu alır, bekleyeni düzenler/siler, geleceği iptal eder | Erişim yok | Kendi verisiyle sınırlı `/api/evcilhayvanlar/{id}/asilar`, `/api/randevular` ve tüm MCP araçları |
| **Veteriner** | Hekim paneli ve çalışma programı erişimi | Randevulu olduğu hastanın kartını görür ve aşı kaydı ekleyebilir | Kendi randevularını onaylar/reddeder, muayene notu girip tamamlar | `/VeterinerPanel`, `/VeterinerPanel/Programim` | İlgili randevu detayı ve MCP araçları |
| **Admin** | Tüm sayfalara tam erişim | Tüm hayvanlar ve aşı kayıtları üzerinde tam yetki | Tüm randevuları görüntüler, onaylar/reddeder, iptal/silme yapar | `/Admin`, `/Admin/Kullanicilar`, `/Admin/Klinik`, Hizmet/Veteriner/Müsaitlik CRUD | Tüm API uçları (`AdminApiPolicy` dahil: `/api/raporlar/hizmet-ciro`) |

## Veritabanı Modeli (ER Diyagramı)

```mermaid
erDiagram
    AspNetUsers ||--o{ EvcilHayvanlar : "sahip olur"
    AspNetUsers |o--o| Veterinerler : "hesabi"
    Klinikler ||--o{ Hizmetler : "sunar"
    Klinikler ||--o{ Veterinerler : "calistirir"
    Veterinerler ||--o{ VeterinerHizmetler : "verebilir"
    Hizmetler ||--o{ VeterinerHizmetler : "atanir"
    Veterinerler ||--o{ VeterinerMusaitlikler : "calisma saatleri"
    EvcilHayvanlar ||--o{ AsiKayitlari : "asi gecmisi"
    EvcilHayvanlar ||--o{ Randevular : "randevu alir"
    Veterinerler ||--o{ Randevular : "muayene eder"
    Hizmetler ||--o{ Randevular : "icerdigi hizmet"

    AspNetUsers {
        string Id PK
        string Email
        string AdSoyad
        string PhoneNumber
    }
    Klinikler {
        int Id PK
        string Ad
        string Adres
        string Telefon
        time AcilisSaati
        time KapanisSaati
    }
    Hizmetler {
        int Id PK
        string Ad
        string Aciklama
        int SureDakika
        decimal Ucret
        int KlinikId FK
    }
    Veterinerler {
        int Id PK
        string AdSoyad
        string UzmanlikAlani
        string Telefon
        string Email
        string KullaniciId FK
        int KlinikId FK
    }
    VeterinerHizmetler {
        int VeterinerId PK,FK
        int HizmetId PK,FK
    }
    VeterinerMusaitlikler {
        int Id PK
        int VeterinerId FK
        int Gun
        time BaslangicSaati
        time BitisSaati
    }
    EvcilHayvanlar {
        int Id PK
        string Ad
        string Tur
        string Irk
        date DogumTarihi
        double Kilo
        string FotografYolu
        string SahipId FK
    }
    AsiKayitlari {
        int Id PK
        string AsiAdi
        date YapildigiTarih
        date SonrakiDozTarihi
        string Notlar
        int EvcilHayvanId FK
    }
    Randevular {
        int Id PK
        int EvcilHayvanId FK
        int VeterinerId FK
        int HizmetId FK
        datetime TarihSaat
        int SureDakika
        decimal Ucret
        int Durum
        string MuayeneNotu
        datetime OlusturulmaTarihi
    }
```

### Tablolar ve İlişkiler

- **`AspNetUsers` (`Identity`) – `EvcilHayvanlar` (`1–N`) ve `Veterinerler` (`1–0..1`):** Üye hesapları birden fazla evcil hayvana sahip olabilir; veteriner rolündeki hesaplar ise tekil `KullaniciId` indeksi üzerinden bir hekim kaydına bağlanır.
- **`Klinikler` – `Hizmetler` ve `Veterinerler` (`1–N`):** Kliniğin açılış/kapanış saatleri tüm hekim çalışma programları için üst sınırı belirler.
- **`VeterinerHizmetler` (`N–N` Ara Tablo):** `(VeterinerId, HizmetId)` bileşik anahtarıyla her hekimin verebildiği hizmetler tanımlanır.
- **`VeterinerMusaitlikler` (`1–N`):** Hekimlerin haftalık çalışma aralıklarını tutar; `(VeterinerId, Gun, BaslangicSaati)` tekil indeksi ile aynı saate çakışan blok açılması önlenir.
- **`EvcilHayvanlar` – `AsiKayitlari` (`1–N`):** Her hayvanın geçmiş aşılarını ve varsa `SonrakiDozTarihi` üzerinden yaklaşan/gecikmiş aşı takibini saklar.
- **`Randevular` (`N–1`):** Evcil hayvan, hekim ve hizmeti bir araya getirir; geçmiş kayıt bütünlüğü için `SureDakika` ile `Ucret` değerlerini randevu anındaki haliyle saklar ve bağlı ana kayıtların doğrudan silinmesini önlemek için `Restrict` silme kuralını kullanır.

## REST API Uçları

REST API uçları entity yerine DTO modelleri döndürür, LINQ sorguları ile filtreleme yapar ve uygun HTTP durum kodlarını (`200`, `201`, `400`, `401`, `403`, `404`) kullanır. Yetkili uçlar oturum çerezi veya `Authorization: Basic <base64(email:sifre)>` ile doğrulanır.

| Metot | Uç Nokta | Yetki | Açıklama |
| :--- | :--- | :--- | :--- |
| `GET` | `/api/veterinerler?hizmetId=&uzmanlik=` | Herkese Açık | Veteriner hekimleri hizmet ve uzmanlık filtresiyle DTO olarak listeler (`200`). |
| `GET` | `/api/veterinerler/{id}` | Herkese Açık | Tek veteriner detayını getirir (`200` / `404`). |
| `GET` | `/api/randevular/uygun-saatler?hizmetId=&tarih=&veterinerId=` | Herkese Açık | Tarih (`YYYY-MM-DD`) ve hizmete göre boş saatleri döndürür (`200` / `400` / `404`). |
| `GET` | `/api/evcilhayvanlar/{id}/asilar` | `ApiPolicy` (Sahip / Admin) | Evcil hayvanın gecikmiş, gelecek ve tüm aşı takvimini döndürür (`200` / `401` / `403` / `404`). |
| `GET` | `/api/randevular/{id}` | `ApiPolicy` (Sahip / İlgili Hekim / Admin) | Randevu detayını DTO olarak döndürür (`200` / `401` / `403` / `404`). |
| `POST` | `/api/randevular` | `ApiPolicy` (Üye / Admin) | Çakışma ve müsaitlik kontrolüyle `Bekliyor` durumunda randevu oluşturur (`201` / `400` / `401` / `403` / `404`). |
| `GET` | `/api/raporlar/hizmet-ciro` | `AdminApiPolicy` (`Admin`) | Onaylı ve tamamlanan randevular üzerinden hizmet bazlı ciro raporu döndürür (`200` / `401` / `403`). |

### Örnek İstek ve Cevaplar

**1. Uygun saatleri sorgulama (`GET /api/randevular/uygun-saatler?hizmetId=1&tarih=2026-12-16`) — `200 OK`:**

```json
[
  {
    "veterinerId": 1,
    "veterinerAdSoyad": "Dr. Ayşe Yılmaz",
    "uzmanlikAlani": "Dahiliye ve Aşılama",
    "bosSaatler": ["09:00", "09:30", "10:00", "10:30", "11:00", "14:00", "14:30"]
  }
]
```

**2. Randevu oluşturma (`POST /api/randevular`) — `201 Created`:**

```json
// İstek gövdesi
{
  "evcilHayvanId": 1,
  "hizmetId": 1,
  "veterinerId": 1,
  "tarihSaat": "2026-12-16T14:00:00"
}
```

```json
// Yanıt (201 Created)
{
  "id": 12,
  "evcilHayvanId": 1,
  "evcilHayvanAdi": "Pamuk",
  "hizmetId": 1,
  "hizmetAdi": "Genel Muayene",
  "veterinerId": 1,
  "veterinerAdSoyad": "Dr. Ayşe Yılmaz",
  "tarihSaat": "2026-12-16T14:00",
  "sureDakika": 30,
  "ucret": 500,
  "durum": "Bekliyor",
  "muayeneNotu": null
}
```

## MCP Sunucusu ve Araçları

Uygulama `ModelContextProtocol.AspNetCore` kullanılarak `/mcp` adresinde Streamable HTTP tabanlı bir MCP sunucusu sunar. Tüm araçlar mevcut MVC ve REST API katmanıyla aynı servis arayüzlerini (`IHizmetService`, `IEvcilHayvanService`, `IRandevuService`, `IAsiService`) kullanır ve `McpPolicy` (`Basic` kimlik doğrulama veya Identity oturumu) ile korunur; her kullanıcı yalnızca kendi evcil hayvan verilerine erişebilir.

| Araç Adı | Tür | Parametreler | Açıklama |
| :--- | :--- | :--- | :--- |
| `evcil_hayvanlarim` | Okuma | - | Oturum açmış kullanıcının hayvanlarını (Admin için tüm hayvanları) ID ve özet bilgilerle listeler. |
| `hizmetleri_listele` | Okuma | - | Klinikte sunulan hizmetleri, süre ve ücret bilgileriyle döndürür. |
| `uygun_saatler` | Okuma | `hizmetId`, `tarih` (`YYYY-MM-DD`), `veterinerId?` | Seçilen tarih ve hizmet için müsait hekimleri ve boş saatleri döndürür. |
| `asi_takvimi` | Okuma | `hayvanAdi?`, `evcilHayvanId?` | Hayvanın bir sonraki aşısını, gecikmiş ve gelecek aşılarını getirir. |
| `randevu_olustur` | Yazma | `hizmetId`, `veterinerId`, `tarihSaat` (`YYYY-MM-DDTHH:mm`), `hayvanAdi?`, `evcilHayvanId?` | `Bekliyor` durumunda randevu oluşturur; çakışma veya yetki hatasında nedenini açıklar. |

### MCP Inspector Bağlantısı

- **Transport Type:** `Streamable HTTP`
- **URL:** `http://localhost:5165/mcp`
- **Authentication Header:** `Authorization: Basic <base64(email:sifre)>`

![MCP Inspector ile asi_takvimi araç çağrısı](docs/screenshots/mcp-inspector.png)

## Otomatik Testler

İş kuralları, REST API uçları ve MCP sunucusu `VetKlinik.Tests` projesindeki xUnit testleriyle (38 test) doğrulanır:

```bash
dotnet test VetKlinik.slnx
```

| Test Sınıfı | Kapsam |
| :--- | :--- |
| `RandevuServiceTests` | Geçerli randevu, geçmiş tarih, hekimin vermediği hizmet, müsaitlik dışı saat, hekim ve hayvan bazlı çakışma, bitişik slot, IDOR, `haricRandevuId`, durum geçişleri, geçmiş randevu iptali ve ciro raporu |
| `AsiServiceTests` | Aşı tarih kuralları, başka üyenin hayvanına erişim engeli, randevulu hekimin aşı ekleyebilmesi ve ad ile aramada kullanıcı izolasyonu |
| `VeterinerMusaitlikTests` | Klinik çalışma saatleri dışı ve çakışan müsaitlik kayıtlarının reddedilmesi |
| `RestApiIntegrationTests` | `WebApplicationFactory` üzerinden `/api/*` DTO yanıtları, LINQ filtreleme, `200`/`201`/`400`/`401`/`403`/`404` durum kodları ve özel HTML 404 ayrımı |
| `McpIntegrationTests` | `/mcp` Streamable HTTP uç noktası üzerinde `401 Basic` doğrulama, `tools/list`, kullanıcı izolasyonu ve `randevu_olustur` çakışma senaryoları |
| `ProfilVeAramaIntegrationTests` | `/Hesap/Profil` ad-soyad/şifre güncelleme akışı, `/EvcilHayvan` ve `/Randevu` arama filtreleri ile müsaitlik formu istemci validasyonu |
| `HizliRandevuVeKullanicilarTests` | Hasta kartı/aşı hatırlatıcısı hızlı randevu ön seçimi, IDOR engeli, veterinerin `/Randevu/Al` ve `/EvcilHayvan` liste/ekleme erişim engeli ile `/Admin/Kullanicilar` rol/arama filtreleri |

## Ekran Görüntüleri

### Ana Sayfa ve Klinik Tanıtımı
![Ana Sayfa](docs/screenshots/ana-sayfa.png)

### Yönetim Paneli (Admin)
![Yönetim Paneli](docs/screenshots/admin-paneli.png)

### Evcil Hayvan Detayı ve Aşı Takibi
![Evcil Hayvan Detayı](docs/screenshots/evcil-hayvan-detay.png)

### Çakışmasız Randevu Oluşturma
![Randevu Al](docs/screenshots/randevu-al.png)

### Hekim Paneli (Veteriner)
![Hekim Paneli](docs/screenshots/hekim-paneli.png)

### Kayıtlı Kullanıcılar (Admin)
![Kayıtlı Kullanıcılar](docs/screenshots/admin-kullanicilar.png)

### Hesap Profili ve Şifre Güncelleme
![Hesap Profili](docs/screenshots/hesap-profil.png)
