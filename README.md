# Veteriner Kliniği Randevu ve Hasta Takip Sistemi

- **Proje Başlığı:** Veteriner Kliniği Randevu ve Hasta Takip Sistemi
- **Öğrenci Numarası - Adı Soyadı:** B241200066 - Burhan Melih Taşcıoğlu
- **GitHub Bağlantısı:** https://github.com/BMelihT/VeterinlerKlinikSistemi

---

## 1. Proje Tanıtımı

**PatiVet — Veteriner Kliniği Randevu ve Hasta Takip Sistemi**, **ASP.NET Core MVC (.NET 10 LTS)**, **Entity Framework Core (Code First & SQL Server)**, **ASP.NET Core Identity**, **LINQ destekli REST API** ve **Model Context Protocol (MCP)** kullanılarak geliştirilmiş kapsamlı bir hayvan sağlığı, aşı ve randevu yönetim platformudur.

Uygulama; birden fazla veteriner kliniğinin çalışma saatleri ve hizmet tanımlamalarını, veteriner hekimlerin uzmanlık alanları ile haftalık müsaitlik takvimlerini, hayvan sahiplerinin evcil hayvan profillerini, aşı takvimlerini, muayene notlarını ve hizmet süresi duyarlı randevu süreçlerini tek merkezden yönetir. Ayrıca kendi işlevlerini dış yapay zekâ asistanlarının güvenli biçimde çağırabileceği yetkilendirilmiş bir **MCP sunucusu (`/mcp`)** olarak sunar.

### Öne Çıkan Özellikler ve Mimari Yaklaşım
- **Ortak Servis Katmanı Mimarisi:** MVC Controller'lar, REST API Controller'lar ve MCP araçları iş kurallarını tek yerde yürütmek için aynı servis katmanını (`IKlinikServisi`, `IVeterinerServisi`, `IEvcilHayvanServisi`, `IAsiServisi`, `IRandevuServisi`, `IRaporServisi`) kullanır.
- **Çoklu Klinik, Şehir ve Gelişmiş Filtreleme:** Klinikler şehir, açık/kapalı durumu, hizmet ve sıralama kriterlerine göre; veteriner hekimler ise şehir, klinik, verebildiği hizmet, müsait gün ve uzmanlık etiketlerine göre filtrelenebilir.
- **Süre Duyarlı Randevu ve Çakışma Motoru:** Randevu oluşturulurken seçilen hizmetin süresi (`SureDakika`) hesaba katılarak hekimin o günkü çalışma aralığı ve mevcut randevularıyla çakışma kontrolü yapılır. Randevular `Bekliyor` durumunda açılır; ilgili veteriner hekim veya Admin tarafından onaylanır, reddedilir ya da tamamlanarak muayene notu girilir.
- **Evcil Hayvan ve Aşı Takibi:** Hazır tür seçimi (`Kedi`, `Köpek`, `Kuş`, `Tavşan`, `Hamster`, `Kaplumbağa` veya `Diğer` manuel giriş), türe göre vektörel ikonlar, fotoğraf yükleme desteği ve kalan gün hesaplamalı aşı takvimi sunulur.
- **Rol Duyarlı Canlı Bildirim Merkezi (`ViewComponent`):** Üyeler için geciken/yaklaşan aşı hatırlatmalarını ve aktif randevu durumlarını; Veteriner ve Admin rolleri için onay bekleyen randevu taleplerini üst bildirim menüsünde canlı olarak listeler.
- **Rol Bazlı Yetkilendirme ve IDOR Koruması:** `Admin`, `Veteriner` ve `Uye` olmak üzere üç rol bulunur. Bir üye URL üzerinden `id` değiştirerek başka bir üyenin evcil hayvanına, aşı kaydına veya randevusuna erişemez (`403 Forbidden` / Erişim Engellendi).
- **İstemci ve Sunucu Tarafı Doğrulama:** Tüm formlarda `DataAnnotations`, `jquery-validation` ve servis katmanı iş kuralı kontrolleri birlikte çalışır.

### Katmanlı Mimari Diyagramı

```mermaid
flowchart TD
    UI["MVC Arayüzleri (Bootstrap 5 + ViewComponent + jQuery Validation)"] --> MVC["MVC Controller Katmanı"]
    Client["Tarayıcı Fetch / Harici İstemci"] --> API["REST API Controller Katmanı (DTO + LINQ)"]
    AI["Yapay Zekâ Asistanı / MCP Inspector"] --> MCP["MCP Sunucusu (/mcp - API Anahtarı Korumalı)"]

    MVC --> Servisler["Ortak İş Mantığı ve Servis Katmanı"]
    API --> Servisler
    MCP --> Servisler

    Servisler --> Yetki["Rol Yetkilendirme & Sahiplik (IDOR) Kontrolü"]
    Servisler --> DB["UygulamaDbContext (EF Core Code First + Identity)"]
    DB --> SQL["SQL Server (LocalDB - VeterinerKlinikDb)"]
```

### Kullanılan Teknolojiler

| Katman | Teknoloji / Kütüphane |
| :--- | :--- |
| Çatı & Dil | ASP.NET Core MVC & Web API (.NET 10 LTS), C# |
| Veritabanı & ORM | Microsoft SQL Server (LocalDB), Entity Framework Core 10 (Code First, Migration), LINQ |
| Kimlik & Yetki | ASP.NET Core Identity + Özel `McpAnahtar` Kimlik Doğrulama İşleyicisi |
| Yapay Zekâ (MCP) | `ModelContextProtocol.AspNetCore` (Streamable HTTP `/mcp`) |
| Ön Yüz | HTML5, CSS3, Bootstrap 5, JavaScript (`fetch`), jQuery, `jquery-validation`, Özel SVG İkonlar |

---

## 2. Veritabanı Modeli ve ER Diyagramı

Veritabanı **Entity Framework Core Code First** yaklaşımıyla tasarlanmış ve `UygulamaDbContext` üzerinde Fluent API kurallarıyla yapılandırılmıştır. SQL Server'da çoklu kaskad silme döngülerini (multiple cascade paths) önlemek ve geçmiş klinik kayıtlarının bütünlüğünü korumak amacıyla ilişkilerde kontrollü `DeleteBehavior.Restrict` kuralları uygulanmıştır.

```mermaid
erDiagram
    Kullanici ||--o{ EvcilHayvan : "sahiptir (SahipId)"
    Kullanici ||--o| Veteriner : "hesabidir (KullaniciId)"
    Klinik ||--o{ Hizmet : "sunar"
    Klinik ||--o{ Veteriner : "calistirir"
    Klinik ||--o{ Randevu : "ev sahipligi yapar"
    Veteriner ||--o{ VeterinerHizmet : "verebilir"
    Hizmet ||--o{ VeterinerHizmet : "atanir"
    Veteriner ||--o{ VeterinerMusaitlik : "musaitlik tanimlar"
    Veteriner ||--o{ Randevu : "muayene eder"
    EvcilHayvan ||--o{ Randevu : "randevu alir"
    Hizmet ||--o{ Randevu : "hizmet turu"
    EvcilHayvan ||--o{ AsiKaydi : "asi gecmisi"
    Veteriner ||--o{ AsiKaydi : "uygular"

    Kullanici {
        string Id PK
        string Email
        string AdSoyad
        string McpApiAnahtari
        datetime KayitTarihi
    }

    Klinik {
        int Id PK
        string Ad
        string Adres
        string Telefon
        string Eposta
        time AcilisSaati
        time KapanisSaati
        bool AktifMi
        datetime OlusturulmaTarihi
    }

    Hizmet {
        int Id PK
        int KlinikId FK
        string Ad
        string Aciklama
        int SureDakika
        decimal Ucret
        bool AktifMi
    }

    Veteriner {
        int Id PK
        int KlinikId FK
        string KullaniciId FK
        string AdSoyad
        string UzmanlikAlanlari
        string Biyografi
        bool AktifMi
    }

    VeterinerHizmet {
        int VeterinerId PK, FK
        int HizmetId PK, FK
    }

    VeterinerMusaitlik {
        int Id PK
        int VeterinerId FK
        int Gun
        time BaslangicSaati
        time BitisSaati
    }

    EvcilHayvan {
        int Id PK
        string SahipId FK
        string Ad
        string Tur
        string Irk
        date DogumTarihi
        decimal Kilo
        string FotografYolu
        datetime KayitTarihi
    }

    AsiKaydi {
        int Id PK
        int EvcilHayvanId FK
        int VeterinerId FK
        string AsiAdi
        date YapildigiTarih
        date SonrakiDozTarihi
        string Notlar
    }

    Randevu {
        int Id PK
        int KlinikId FK
        int EvcilHayvanId FK
        int VeterinerId FK
        int HizmetId FK
        datetime BaslangicTarihSaat
        datetime BitisTarihSaat
        int SureDakika
        decimal Ucret
        int Durum
        string MuayeneNotu
        string RedNedeni
        datetime OlusturulmaTarihi
    }
```

### Temel Tabloların Açıklaması
- **`Kullanici` (`AspNetUsers`):** ASP.NET Core Identity kullanıcı tablosunu genişletir; `AdSoyad`, `KayitTarihi` ve MCP yetkilendirmesi için benzersiz `McpApiAnahtari` alanlarını barındırır.
- **`Klinik` ve `Hizmet`:** Sistemdeki veteriner kliniklerini, açılış-kapanış saatlerini ve her kliniğin sunduğu hizmetlerin süre (`SureDakika`) ile ücret (`Ucret`) bilgilerini tutar.
- **`Veteriner`, `VeterinerHizmet` ve `VeterinerMusaitlik`:** Kliniklerde görev yapan hekimleri, hekim-hizmet çoka-çok (`N:M`) yetkinlik eşleştirmesini ve haftanın günlerine göre çalışma saat aralıklarını tutar.
- **`EvcilHayvan` ve `AsiKaydi`:** Üyelere ait evcil hayvanların kimlik/kilo/fotoğraf bilgilerini, yapılan aşılarını ve bir sonraki doz (`SonrakiDozTarihi`) hatırlatma tarihlerini saklar.
- **`Randevu`:** Başlangıç ve bitiş zamanı, anlık hizmet süresi/ücreti, onay durumu (`Bekliyor`, `Onaylandi`, `Reddedildi`, `Tamamlandi`, `IptalEdildi`), red nedeni ve tamamlanan muayeneler için hekimin girdiği `MuayeneNotu` bilgisini tutar.

---

## 3. Kurulum ve Varsayılan Test Hesapları

1. Depoyu bilgisayarınıza klonlayın ve çözümü Visual Studio veya .NET 10 CLI ile açın.
2. `appsettings.json` dosyasında yerel SQL Server LocalDB (`VeterinerKlinikDb`) bağlantısı Windows kimlik doğrulamasıyla (`Trusted_Connection=True`, parola içermez) yapılandırılmıştır.
3. Package Manager Console'da `Update-Database` (veya terminalde `dotnet ef database update`) komutunu çalıştırın.
4. Uygulamayı başlattığınızda `VeriTohumlayici` örnek sağlık merkezlerini (Sakarya ve Kocaeli), hizmetleri, veteriner hekimleri (*Vet. Hek. Sinan Karahan*, *Vet. Hek. Defne Öztürk*, *Vet. Hek. Burak Çetin*), örnek evcil hayvanları (*Tarçın - Ankara Kedisi*, *Limon - Sultan Papağanı / Kuş*, *Badem - Cavalier King Charles*, *Fındık - Hollanda Lop Tavşanı*) ve aşağıdaki hazır kullanıcı hesaplarını otomatik olarak oluşturur:

| Rol | E-Posta | Şifre | Yetki Özeti |
| :--- | :--- | :--- | :--- |
| **Admin** | `b241200066@sakarya.edu.tr` | `sau` | Klinik, hizmet, hekim CRUD, tüm randevular ve hizmet ciro raporu |
| **Veteriner** | `veteriner@vetklinik.com` | `sau` | Kendi müsaitlik saatleri, randevu onay/red, muayene notu ve aşı kaydı |
| **Üye** | `uye@vetklinik.com` | `sau` | Evcil hayvan CRUD, randevu alma, aşı takibi ve kişisel MCP anahtarı |

---

## 4. REST API Uçları ve Örnek İstek / Cevap

REST API katmanı doğrudan veritabanı varlıkları (Entity) yerine **DTO (`VeterinerDto`, `UygunSaatDto`, `EvcilHayvanAsiOzetDto`, `HizmetCiroRaporDto`, `YonetimOzetDto`)** döndürür ve LINQ sorgularıyla filtreleme/gruplama yapar.

| HTTP Metodu | Uç (Endpoint) | Yetki | Açıklama |
| :--- | :--- | :--- | :--- |
| `GET` | `/api/veterinerler?sehir=&klinikId=&hizmetId=&gun=&uzmanlik=` | Herkese Açık | Aktif hekimleri şehir, klinik, hizmet, gün ve uzmanlık LINQ filtreleriyle listeler. |
| `GET` | `/api/veterinerler/{id}` | Herkese Açık | Tek bir veteriner hekimin detay DTO bilgisini döner (`404` kontrolü dahil). |
| `GET` | `/api/veterinerler/uygun?hizmetId=1&tarih=2026-12-22` | Herkese Açık | Seçilen hizmet süresi dikkate alınarak o günkü çakışmasız boş saatleri döner. |
| `GET` | `/api/evcil-hayvanlar/{id}/asilar` | `[Authorize]` (IDOR Korumalı) | Evcil hayvanın geçmiş ve yaklaşan aşılarını döner (`401` / `403` / `404`). |
| `GET` | `/api/raporlar/hizmet-ciro?baslangic=&bitis=&klinikId=` | `[Authorize(Roles = "Admin")]` | LINQ `GroupBy`, `Count` ve `Sum` ile hizmet bazlı randevu ve ciro raporu döner. |
| `GET` | `/api/raporlar/ozet` | `[Authorize(Roles = "Admin")]` | Yönetim paneli genel sistem istatistiklerini döner. |

### Örnek 1: Şehir ve Uzmanlık Filtreli Veteriner Listesi
**İstek:**
```http
GET /api/veterinerler?sehir=Sakarya&uzmanlik=Dahiliye HTTP/1.1
Host: localhost:5000
Accept: application/json
```

**Cevap (`200 OK`):**
```json
[
  {
    "id": 1,
    "klinikId": 1,
    "klinikAd": "Yeşil Vadi Hayvan Sağlığı Merkezi",
    "adSoyad": "Vet. Hek. Sinan Karahan",
    "uzmanlikAlanlari": "Küçük Hayvan, Dahiliye, Koruyucu Hekimlik",
    "verebildigiHizmetler": [
      "Kapsamlı Klinik Muayene",
      "Koruyucu Aşı ve Parazit Uygulaması",
      "Ultrasonik Ağız ve Diş Bakımı"
    ]
  }
]
```

### Örnek 2: Hizmet Türüne Göre Randevu Sayısı ve Ciro Raporu
**İstek:**
```http
GET /api/raporlar/hizmet-ciro?klinikId=1 HTTP/1.1
Host: localhost:5057
Accept: application/json
```

**Cevap (`200 OK`):**
```json
[
  {
    "hizmetId": 1,
    "hizmetAd": "Kapsamlı Klinik Muayene",
    "klinikAd": "Yeşil Vadi Hayvan Sağlığı Merkezi",
    "birimUcret": 650.00,
    "toplamRandevuSayisi": 4,
    "tamamlananRandevuSayisi": 2,
    "onayliVeTamamlananCiro": 1950.00
  }
]
```

---

## 5. Yapay Zekâ Entegrasyonu — MCP Sunucusu (`/mcp`)

Uygulama, resmî **`ModelContextProtocol.AspNetCore`** paketi aracılığıyla `/mcp` adresinde Streamable HTTP protokolüyle çalışan bir MCP sunucusu barındırır. MCP katmanı `McpAnahtarKimlikDogrulamaHandler` ile korunur; her kullanıcı **Profilim** sayfasındaki kendisine özel `McpApiAnahtari` değerini `Authorization: Bearer <anahtar>` (veya `X-Mcp-Api-Key`) başlığıyla göndererek yalnızca kendi yetkisi dahilindeki verilere erişebilir.

### Sunulan MCP Araçları

| Araç Adı | Tür | Parametreler | İşlevi |
| :--- | :--- | :--- | :--- |
| `uygun_saatler` | Okuma | `hizmetId`, `tarih` (`yyyy-MM-dd`) | Seçilen hizmetin süresini dikkate alarak o gün müsait olan hekimleri ve boş saat dilimlerini listeler. |
| `asi_takvimi` | Okuma | `hayvanAdi` (ör. `"Tarçın"`, `"Limon"`) | Oturum açmış kullanıcının evcil hayvanına ait geçmiş ve yaklaşan aşı kayıtlarını döner. |
| `randevu_olustur` | **Veri Yazma** | `evcilHayvanId`, `hizmetId`, `veterinerId`, `tarihSaat` | Sahiplik, müsaitlik ve süre dahil çakışma kontrolü yaparak `Bekliyor` durumunda yeni randevu oluşturur. |
| `bilgilerim_ve_hizmetler` | Okuma | *(Parametresiz)* | Kullanıcının kayıtlı evcil hayvanlarını, son randevularını ve aktif klinik hizmetlerini ID'leriyle listeler. |

### MCP Inspector ile Bağlantı ve Örnek Araç Çağrısı

```powershell
npx @modelcontextprotocol/inspector
```
- **Transport Type:** `Streamable HTTP`
- **URL:** `http://localhost:5057/mcp`
- **Header:** `Authorization: Bearer <Profil_Sayfasindaki_McpApiAnahtari>`

**Örnek `asi_takvimi(hayvanAdi: "Limon")` Çıktısı:**
```json
{
  "basarili": true,
  "evcilHayvan": {
    "id": 2,
    "ad": "Limon",
    "tur": "Kuş",
    "irk": "Sultan Papağanı"
  },
  "yaklasanAsilar": [
    {
      "asiAdi": "Kanatlı Polyoma & Parazit Koruma",
      "sonYapildigiTarih": "2026-07-18",
      "sonrakiDozTarihi": "2026-12-27",
      "gecikmisMi": false,
      "notlar": "Tüy ve gaga kontrolü sağlıklı, koruyucu doz yaklaşıyor."
    }
  ]
}
```

---

## 6. Uygulama ve MCP Ekran Görüntüleri

### Ana Sayfa, PatiVet Doğa Vitrini ve Hızlı Uzman Arama
![Ana Sayfa ve Hızlı Arama](docs/gorseller/01-anasayfa.png)

### Şehir ve Açık/Kapalı Durum Filtreli Veteriner Klinikleri
![Veteriner Klinikleri](docs/gorseller/02-klinikler.png)

### Şehir, Süre ve Ücret Detaylı Poliklinik Hizmetleri
![Poliklinik Hizmetleri](docs/gorseller/03-hizmetler.png)

### Şehir, Klinik, Hizmet Yetkinliği ve Müsait Gün Filtreli Veteriner Hekimler
![Veteriner Hekimlerimiz](docs/gorseller/04-veterinerler.png)

### Aşı Takvimi, Kalan Gün Sayacı ve Tür Bazlı Filtreleme
![Aşı Takvimi](docs/gorseller/05-asi-takvimi.png)

### Sabah / Öğle / Akşam Saat Dilimleri ve Canlı Randevu Bileti
![Yeni Randevu Planla](docs/gorseller/06-randevu-planla.png)

### Takvim Yaprağı Görünümlü Randevu Akışı
![Randevu Takvimim](docs/gorseller/07-randevu-takvimim.png)

### Veteriner Hekim Müsaitlik Yönetimi ve Canlı Bildirim Merkezi
![Hekim Müsaitlik ve Bildirim Merkezi](docs/gorseller/08-hekim-musaitlik-ve-bildirim.png)

### Onaylı Randevu Detayı ve Hekim Muayene Notu Ekranı
![Hekim Muayene Notu](docs/gorseller/09-hekim-muayene-notu.png)

### Admin Yönetim Paneli ve Hizmet Bazlı Ciro Raporu (REST API)
![Admin Yönetim Paneli ve Ciro Raporu](docs/gorseller/10-yonetim-ciro-raporu.png)

### MCP Inspector Üzerinden Yetkilendirilmiş Araç Çağrısı (`asi_takvimi`)
![MCP Inspector Araç Çağrısı](docs/gorseller/11-mcp-inspector.png)
