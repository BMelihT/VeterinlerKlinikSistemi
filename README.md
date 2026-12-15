# Veteriner Kliniği Randevu ve Hasta Takip Sistemi

- **Proje Başlığı:** Veteriner Kliniği Randevu ve Hasta Takip Sistemi
- **Öğrenci Numarası - Adı Soyadı:** B241200066 - [Ad Soyad]
- **Ders Grubu:** [Ders Grubu]
- **GitHub Bağlantısı:** https://github.com/BMelihT/VeterinlerKlinikSistemi

---

## 1. Proje Hakkında

Bu proje, **ASP.NET Core MVC (.NET 10 LTS)** ve **Entity Framework Core (SQL Server / Code First)** kullanılarak geliştirilmiş çoklu klinik destekli bir **Veteriner Kliniği Randevu ve Hasta Takip Sistemi** uygulamasıdır.

Sistem; veteriner kliniklerinin çalışma saatleri ve hizmetlerini, veteriner hekimlerin uzmanlık alanları ve haftalık müsaitlik takvimlerini, evcil hayvanların muayene/aşı geçmişlerini ve çakışma kontrollü randevu süreçlerini tek bir çatı altında yönetir. Ayrıca dış istemciler ve yönetim raporları için **LINQ + DTO tabanlı REST API** uçları ile yapay zekâ asistanlarının doğrudan bağlanabildiği yetkilendirilmiş bir **MCP (Model Context Protocol)** sunucusu içerir.

### Temel Özellikler
- **Çoklu Klinik ve Hizmet Yönetimi:** Klinik çalışma saatleri, hizmet süreleri (dakika) ve ücret tanımlamaları (CRUD).
- **Veteriner Hekim ve Müsaitlik Yönetimi:** Hekim uzmanlık alanları, verebildiği hizmetlerin eşleştirilmesi ve gün bazlı çalışma saatleri.
- **Evcil Hayvan ve Aşı Takibi:** Fotoğraf yükleme desteği, geçmiş ve yaklaşan aşı takvimi, tamamlanan randevular için hekim muayene notu.
- **Süre Duyarlı Randevu ve Çakışma Motoru:** Hizmet süresi hesaba katılarak hekim müsaitliği ve mevcut randevularla çakışma kontrolü, onay/red/iptal akışı.
- **Rol Bazlı Yetkilendirme ve IDOR Koruması:** `Admin`, `Veteriner` ve `Uye` rolleri; üyelerin yalnızca kendi hayvanlarına ve randevularına erişebilmesi.
- **REST API & Yönetim Paneli:** LINQ gruplama ve filtreleme sorgularıyla DTO döndüren API uçları ve hizmet bazlı ciro raporlama ekranı.
- **MCP Sunucusu (`/mcp`):** Kullanıcıya özel `McpApiAnahtari` ile korunan 4 yapay zekâ aracı.

---

## 2. Kullanılan Teknolojiler

| Katman | Teknoloji |
| :--- | :--- |
| Web Çatısı | ASP.NET Core MVC & Web API (.NET 10 LTS, C#) |
| Veritabanı & ORM | Microsoft SQL Server (LocalDB), Entity Framework Core 10 (Code First, Migration), LINQ |
| Kimlik Doğrulama | ASP.NET Core Identity (Rol Bazlı Yetkilendirme + Özel MCP API Anahtarı Şeması) |
| Yapay Zekâ (MCP) | `ModelContextProtocol.AspNetCore` (Streamable HTTP `/mcp`) |
| Ön Yüz | HTML5, CSS3, Bootstrap 5, JavaScript (`fetch`), jQuery & `jquery-validation` |

MVC Controller'lar, REST API Controller'lar ve MCP araçları iş kurallarını tek merkezden yürütmek için aynı **Servis Katmanını** (`IKlinikServisi`, `IVeterinerServisi`, `IEvcilHayvanServisi`, `IAsiServisi`, `IRandevuServisi`, `IRaporServisi`) kullanır.

---

## 3. Veritabanı Modeli (ER Diyagramı)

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
    }
```

---

## 4. Kurulum ve Varsayılan Hesaplar

1. Depoyu klonlayın ve çözümü Visual Studio 2022/2026 veya .NET 10 CLI ile açın.
2. `appsettings.json` dosyasında SQL Server LocalDB (`VeterinerKlinikDb`) bağlantısı tanımlıdır (parola içermez, Windows Trusted Connection kullanır).
3. Veritabanını oluşturmak için Package Manager Console üzerinden `Update-Database` (veya terminalden `dotnet ef database update`) komutunu çalıştırın.
4. Uygulama ilk kez çalıştığında `VeriTohumlayici` örnek klinikleri, hizmetleri, hekimleri, evcil hayvan kaydını ve aşağıdaki başlangıç hesaplarını otomatik oluşturur:

| Rol | E-Posta | Şifre |
| :--- | :--- | :--- |
| **Admin** | `b241200066@sakarya.edu.tr` | `sau` |
| **Veteriner** | `veteriner@vetklinik.com` | `sau` |
| **Üye** | `uye@vetklinik.com` | `sau` |

---

## 5. REST API Uçları ve Örnek İstek / Cevap

Tüm API uçları doğrudan Entity yerine **DTO** nesneleri döndürür ve uygun HTTP durum kodlarını (`200`, `400`, `401`, `403`, `404`) kullanır.

| Metot | Uç (Endpoint) | Yetki | Açıklama |
| :--- | :--- | :--- | :--- |
| `GET` | `/api/veterinerler?klinikId=&uzmanlik=` | Herkese Açık | Aktif veteriner hekimleri LINQ filtresiyle listeler (`VeterinerDto`). |
| `GET` | `/api/veterinerler/{id}` | Herkese Açık | Seçilen veteriner hekimin detay bilgisini döner. |
| `GET` | `/api/veterinerler/uygun?hizmetId=1&tarih=2026-12-20` | Herkese Açık | Seçilen hizmet ve tarihte boş saat aralıklarını döner (`UygunSaatDto`). |
| `GET` | `/api/evcil-hayvanlar/{id}/asilar` | Giriş Yapmış (IDOR Korumalı) | Evcil hayvanın geçmiş ve yaklaşan aşı özetini döner (`EvcilHayvanAsiOzetDto`). |
| `GET` | `/api/raporlar/hizmet-ciro?baslangic=&bitis=&klinikId=` | Sadece `Admin` | Hizmet türüne göre randevu sayısı ve ciro raporunu döner (`HizmetCiroRaporDto`). |
| `GET` | `/api/raporlar/ozet` | Sadece `Admin` | Yönetim paneli özet sayaçlarını döner (`YonetimOzetDto`). |

### Örnek İstek
```http
GET /api/veterinerler?klinikId=1 HTTP/1.1
Host: localhost:5000
Accept: application/json
```

### Örnek Cevap (`200 OK`)
```json
[
  {
    "id": 1,
    "klinikId": 1,
    "klinikAd": "Sakarya Merkez Veteriner Klinigi",
    "adSoyad": "Dr. Ahmet Yilmaz",
    "uzmanlikAlanlari": "Kucuk Hayvan, Cerrahi",
    "verebildigiHizmetler": [
      "Genel Muayene",
      "Karma Asi Uygulamasi",
      "Kisirlastirma Operasyonu"
    ]
  }
]
```

---

## 6. Yapay Zekâ Entegrasyonu — MCP Sunucusu (`/mcp`)

Uygulama `ModelContextProtocol.AspNetCore` paketiyle `/mcp` adresinde Streamable HTTP tabanlı bir MCP sunucusu barındırır. Her kullanıcı giriş yaptıktan sonra **Profilim** sayfasından kişisel `McpApiAnahtari` değerini kopyalayarak MCP Inspector, VS Code veya Claude Desktop üzerinden bağlanabilir.

### Kimlik Doğrulama Başlığı
- `Authorization: Bearer <McpApiAnahtari>` *(veya `X-Mcp-Api-Key: <McpApiAnahtari>`)*

### Sunulan MCP Araçları
1. **`uygun_saatler(hizmetId, tarih)`** *(Okuma)*: Seçilen klinik hizmeti ve gün (`yyyy-MM-dd`) için uygun veteriner hekimleri ve hizmet süresi dahil çakışmasız boş saatleri listeler.
2. **`asi_takvimi(hayvanAdi)`** *(Okuma - Kullanıcı Korumalı)*: Oturum açmış kullanıcının belirtilen isimdeki evcil hayvanının geçmiş ve yaklaşan aşı takvimini döner.
3. **`randevu_olustur(evcilHayvanId, hizmetId, veterinerId, tarihSaat)`** *(Yazma - Kullanıcı Korumalı)*: Sahiplik, hekim müsaitliği ve çakışma kontrolü yaparak `Bekliyor` durumunda yeni randevu oluşturur; çakışma varsa nedenini açıklar.
4. **`bilgilerim_ve_hizmetler()`** *(Okuma - Kullanıcı Korumalı)*: Kullanıcının kayıtlı evcil hayvanlarını, son randevularını ve aktif klinik hizmetlerini ID numaralarıyla listeler.

### MCP Inspector ile Test
```powershell
npx @modelcontextprotocol/inspector
```
- **Transport Type:** `Streamable HTTP`
- **URL:** `http://localhost:<PORT>/mcp`
- **Header:** `Authorization: Bearer <Profil_Sayfasindaki_Anahtar>`

---

## 7. Ekran Görüntüleri

> *(Uygulama arayüzü ve MCP Inspector çağrı ekran görüntüleri eklenecektir.)*

- Ana Sayfa ve Klinik / Hizmet Vitrini
- Randevu Oluşturma ve Çakışmasız Saat Seçimi
- Evcil Hayvan Detayı ve Aşı Takvimi
- Yönetim Paneli ve Hizmet Bazlı Ciro Raporu
- MCP Inspector Araç Çağrısı (`uygun_saatler`, `asi_takvimi`, `randevu_olustur`)