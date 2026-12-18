# 🐾 Veteriner Kliniği Randevu ve Hasta Takip Sistemi

| | |
|---|---|
| **Öğrenci No** | G231210015 |
| **Ad Soyad** | Ayşe Ayyıldız |
| **Ders Grubu** | 2/A |
| **GitHub** | https://github.com/ays801/VeterinerKlinigi |
| **Ders** | Web Programlama – 2026-2027 Güz Dönemi Proje Ödevi |

---

## İçindekiler

1. [Projenin Tanıtımı](#1-projenin-tanıtımı)
2. [Kullanılan Teknolojiler](#2-kullanılan-teknolojiler)
3. [Kurulum ve Çalıştırma](#3-kurulum-ve-çalıştırma)
4. [Mimari](#4-mimari)
5. [Veritabanı Modeli (ER Diyagramı)](#5-veritabanı-modeli-er-diyagramı)
6. [Roller ve Yetkilendirme](#6-roller-ve-yetkilendirme)
7. [Randevu Kuralları ve Çakışma Kontrolü](#7-randevu-kuralları-ve-çakışma-kontrolü)
8. [Ekran Görüntüleri](#8-ekran-görüntüleri)
9. [REST API](#9-rest-api)
10. [Yapay Zekâ Entegrasyonu – MCP Sunucusu](#10-yapay-zekâ-entegrasyonu--mcp-sunucusu)
11. [Proje Yapısı](#11-proje-yapısı)

---

## 1. Projenin Tanıtımı

**Pati Veteriner Kliniği**, ASP.NET Core MVC ile geliştirilmiş bir veteriner kliniği randevu ve hasta takip sistemidir.
Sistem; kliniğin sunduğu hizmetleri, veteriner hekimlerin uzmanlık alanlarını ve çalışma saatlerini, evcil hayvanların
aşı ve muayene geçmişini ve hayvan sahiplerinin randevularını yönetir.

Uygulama ayrıca kendi işlevlerini bir yapay zekâ asistanının çağırabileceği **araçlar** olarak sunan bir
**MCP (Model Context Protocol) sunucusu** içerir. Böylece hayvan sahibi bir asistana *"Pamuk'un bir sonraki aşısı ne zaman?"*
diye sorduğunda asistan cevabı doğrudan bu uygulamadan alır.

### Özellikler

**Hayvan sahibi (Üye)**
- Kayıt olur, birden fazla evcil hayvan ekler (tür, ırk, doğum tarihi, kilo, isteğe bağlı fotoğraf)
- Aşı kayıtlarını görür / ekler; yaklaşan ve geciken aşılar renkli rozetlerle gösterilir
- Hayvan, hizmet ve tarih seçer; **uygun hekim ve saatleri** görüp tek tıkla randevu talebi oluşturur
- Saati kendisi girerse, uygun değilse sistem **nedenini açıklar** ve o günkü boş saatleri önerir
- Randevularını filtreleyerek izler; saati gelmemiş randevunun tarih, saat, hizmet veya hekimini değiştirir ya da iptal eder; muayene notlarını okur
- Kendi yapay zekâ asistanını MCP token'ı ile hesabına bağlar

**Veteriner**
- Sadece **kendine** alınan randevuları görür; bekleyenleri onaylar / reddeder
- Randevu günü geldiğinde muayene notu girer (randevu "Tamamlandı" olur)
- Tüm hayvanların bilgilerini ve aşı kayıtlarını görür, aşı ekler

**Admin**
- Yönetim paneli: üye / hekim / hayvan sayıları, onay bekleyen randevular, aylık ciro, bugünkü randevular, yaklaşan aşılar
- Hizmet (süre, ücret), klinik (çalışma saatleri), veteriner (uzmanlık, verebildiği hizmetler, giriş hesabı, müsaitlik) yönetimi
- Tüm randevuları yönetir (değiştirme, kalıcı silme dahil), kullanıcıları ve rollerini görür
- Hizmet türüne göre randevu sayısı ve ciro raporu (sayfa verileri REST API'den alır)

---

## 2. Kullanılan Teknolojiler

| Teknoloji | Kullanım |
|---|---|
| ASP.NET Core MVC (.NET 10 LTS), C# | Uygulama, controller ve view'lar |
| Entity Framework Core 10 (Code First, Migration), LINQ | Veri erişimi, sorgular |
| SQLite | Veritabanı (`app.db`, ilk çalıştırmada otomatik oluşur) |
| ASP.NET Core Identity | Üyelik, giriş, roller (Admin / Veteriner / Uye) |
| ASP.NET Core Web API | REST API (DTO, ProblemDetails, doğru HTTP kodları) |
| ModelContextProtocol.AspNetCore 2.4 (MCP C# SDK) | MCP sunucusu (Streamable HTTP, stateless) |
| Bootstrap 5, HTML5, CSS3, JavaScript, jQuery | Arayüz, istemci tarafı doğrulama, rapor sayfası (fetch) |

---

## 3. Kurulum ve Çalıştırma

Gereksinim: **.NET 10 SDK** (Visual Studio 2026 veya `dotnet` CLI).

```bash
git clone https://github.com/ays801/VeterinerKlinigi.git
cd VeterinerKlinigi/VeterinerKlinigi.Web
dotnet run --launch-profile https
```

Visual Studio ile: `VeterinerKlinigi.slnx` dosyasını açıp **F5**.

- Veritabanı ilk çalıştırmada **otomatik** oluşturulur (`Database.MigrateAsync`) ve başlangıç verileri eklenir:
  roller, admin hesabı, klinik, 5 hizmet ve çalışma saatleri tanımlı bir veteriner.
- Adresler: `https://localhost:7103` (uygulama), `http://localhost:5233/mcp` (MCP ucu).

### Hazır hesaplar

| Rol | E-posta | Şifre |
|---|---|---|
| Admin | `g231210015@sakarya.edu.tr` | `sau` |
| Veteriner | `veteriner@klinik.com` | `sau` |
| Üye | *Kayıt Ol sayfasından oluşturulur* | – |

> Bağlantı dizesinde parola yoktur (SQLite dosyası). Veritabanı dosyası, yüklenen fotoğraflar ve MCP token'ları
> depoya konmaz (`.gitignore`).

---

## 4. Mimari

İş kuralları **tek bir servis katmanında** yazılmıştır. MVC sayfaları, REST API ve MCP araçları aynı servisleri çağırır;
böylece örneğin randevu çakışma kuralı üç yerde değil tek yerde bulunur.

```mermaid
flowchart LR
    T[Tarayıcı<br/>MVC sayfaları] -->|Çerez| MVC[MVC Controller'lar]
    JS[Rapor sayfası<br/>fetch] -->|Çerez| API[REST API<br/>/api/...]
    P[Postman / .http] -->|Bearer token| API
    AI[Yapay zekâ asistanı<br/>Claude, VS Code, Inspector] -->|Bearer token| MCP[MCP sunucusu<br/>/mcp]

    MVC --> S
    API --> S
    MCP --> S

    subgraph S[Servis katmanı]
        RS[RandevuService<br/>müsaitlik, çakışma, onay]
        AS[AsiService<br/>aşı takvimi]
        Y[YetkiYardimci<br/>kim neyi görebilir]
    end

    S --> EF[EF Core] --> DB[(SQLite)]
```

| Katman | Dosyalar |
|---|---|
| Model (entity) | `Models/*.cs` |
| Veri erişimi | `Data/ApplicationDbContext.cs`, `Data/Migrations`, `Data/SeedData.cs` |
| Servis (iş kuralları) | `Services/RandevuService.cs`, `Services/AsiService.cs`, `Helpers/YetkiYardimci.cs` |
| MVC | `Controllers/*.cs`, `Views/**` |
| REST API | `Controllers/Api/*.cs`, `Models/Dto/*.cs` |
| MCP | `Mcp/VeterinerMcpAraclari.cs`, `Mcp/McpTokenHandler.cs`, `Services/McpTokenService.cs` |

---

## 5. Veritabanı Modeli (ER Diyagramı)

```mermaid
erDiagram
    AspNetUsers ||--o{ EvcilHayvan : "sahibidir (SahipId)"
    AspNetUsers |o--o| Veteriner : "giriş hesabı (KullaniciId)"
    Veteriner }o--o{ Hizmet : "verebilir (VeterinerHizmetleri)"
    Veteriner ||--o{ MusaitlikSaati : "çalışır"
    EvcilHayvan ||--o{ AsiKaydi : "aşılanır"
    EvcilHayvan ||--o{ Randevu : "alır"
    Veteriner ||--o{ Randevu : "yapar"
    Hizmet ||--o{ Randevu : "içerir"

    AspNetUsers {
        string Id PK
        string Email
        string PasswordHash
    }
    Klinik {
        int Id PK
        string Ad
        string Adres
        string Telefon
        TimeOnly AcilisSaati
        TimeOnly KapanisSaati
    }
    Hizmet {
        int Id PK
        string Ad
        string Aciklama
        int SureDakika
        decimal Ucret
    }
    Veteriner {
        int Id PK
        string AdSoyad
        string UzmanlikAlani
        string Telefon
        string KullaniciId FK
    }
    MusaitlikSaati {
        int Id PK
        int VeterinerId FK
        DayOfWeek Gun
        TimeOnly BaslangicSaati
        TimeOnly BitisSaati
    }
    EvcilHayvan {
        int Id PK
        string Ad
        string Tur
        string Irk
        DateOnly DogumTarihi
        double Kilo
        string FotografYolu
        string SahipId FK
    }
    AsiKaydi {
        int Id PK
        int EvcilHayvanId FK
        string AsiAdi
        DateOnly YapildigiTarih
        DateOnly SonrakiDozTarihi
    }
    Randevu {
        int Id PK
        int EvcilHayvanId FK
        int VeterinerId FK
        int HizmetId FK
        DateTime BaslangicZamani
        int SureDakika
        decimal Ucret
        RandevuDurumu Durum
        string MuayeneNotu
        DateTime OlusturmaTarihi
    }
```

**Tasarım kararları**

- **Veteriner ↔ Hizmet çoka-çok:** Bir hekim birden çok hizmet verir, bir hizmeti birden çok hekim verir
  (`VeterinerHizmetleri` ara tablosu). Randevu alırken sadece o hizmeti veren hekimler listelenir.
- **Randevu süre ve ücreti kopyalar:** Randevu anındaki `SureDakika` ve `Ucret` randevuda saklanır. Hizmetin fiyatı
  sonradan değişse de geçmiş randevuların ücreti ve raporlar bozulmaz.
- **Muayene notu randevudadır:** Her tamamlanan randevu için hekim bir not girer.
- **Silme kısıtları (`Restrict`):** Randevusu olan hizmet, hekim veya hayvan silinemez; arayüz bunu kullanıcıya açıklar.
  Hayvan silinirse aşı kayıtları birlikte silinir (cascade).
- **Randevu durumları:** `Bekliyor` → `Onaylandi` / `Reddedildi`; `Onaylandi` → `Tamamlandi`;
  `Bekliyor` / `Onaylandi` → `IptalEdildi`. Tarihi/saati/hekimi değiştirilen randevu yeniden `Bekliyor` olur.
- **CRUD:** Hizmet, Klinik, Veteriner (+ çalışma saatleri), Evcil Hayvan, Aşı Kaydı ve Randevu için ekleme, listeleme/detay,
  düzenleme ve silme ekranları vardır. Üye randevusunu silmez, iptal eder (kayıt geçmişte kalır); kalıcı silme admin içindir.

---

## 6. Roller ve Yetkilendirme

| İşlem | Admin | Veteriner | Üye |
|---|:-:|:-:|:-:|
| Hizmet / klinik / veteriner yönetimi | ✓ | – | – |
| Yönetim paneli, kullanıcılar, raporlar | ✓ | – | – |
| Evcil hayvan görüntüleme | tümü | tümü | **sadece kendi** |
| Evcil hayvan ekleme / düzenleme / silme | ✓ | – | sadece kendi |
| Aşı kaydı ekleme / düzenleme | ✓ | ✓ | sadece kendi hayvanı |
| Randevu alma | herkes adına | – | sadece kendi hayvanı |
| Randevu onaylama / reddetme / muayene notu | ✓ | **sadece kendi randevuları** | – |
| Randevu değiştirme (tarih / saat / hekim / hizmet) | ✓ | – | sadece kendi |
| Randevu iptali | ✓ | – | sadece kendi |
| Randevu kalıcı silme | ✓ | – | – |

- Rol kontrolü sunucu tarafında `[Authorize(Roles = ...)]` ile yapılır; menüdeki linklerin gizlenmesi sadece görünümdür.
- **Adres çubuğunda id değiştirme koruması:** Kayıtlar her zaman kullanıcının görebileceği kayıtlar arasından aranır
  (`YetkiYardimci.GorulebilirHayvanlar`, `RandevuService.GorulebilirRandevular`). Üye için sorguya
  `WHERE SahipId = <giriş yapan kullanıcı>` eklenir; başkasının hayvanının / randevusunun id'si yazılırsa kayıt bulunamaz
  ve **404** döner (kaydın var olduğu bile belli olmaz). Aynı kural MVC, REST API ve MCP'de geçerlidir.
- Kayıt olan her kullanıcıya otomatik **Uye** rolü verilir. Hayvan eklenirken sahip bilgisi formdan değil giriş yapan
  kullanıcıdan alınır.
- Doğrulama **hem istemci** (jQuery Validation, HTML5) **hem sunucu** (DataAnnotations + `ModelState` + servis kuralları)
  tarafında yapılır. Hata mesajları Türkçedir.

---

## 7. Randevu Kuralları ve Çakışma Kontrolü

Randevu oluşturma (`RandevuService.OlusturAsync`) sırasıyla şunları kontrol eder:

1. Evcil hayvan kullanıcıya ait mi?
2. Hizmet var mı, seçilen hekim bu hizmeti veriyor mu?
3. Saat geçmişte mi?
4. **Hizmetin tamamı** hekimin o günkü çalışma aralıklarından birine sığıyor mu?
   (Ör. 16:00'da başlayan 120 dakikalık kısırlaştırma, 17:00'de çıkan hekime sığmaz.)
5. **Hizmet süresi dahil**, hekimin başka bir aktif (Bekliyor / Onaylandı) randevusuyla çakışıyor mu?
6. Aynı hayvanın o saatte başka bir randevusu var mı?

İki zaman aralığı şu koşulda çakışır (bitiş = başlangıç + hizmet süresi):

```
yeniBaşlangıç < eskiBitiş  VE  eskiBaşlangıç < yeniBitiş
```

`10:00–10:30` ile `10:30–11:00` çakışmaz. Reddedilen ve iptal edilen randevular saati boşaltır.
Kural ihlal edilirse kullanıcıya nedeni ve o gün için boş saatler gösterilir, örneğin:

> Dr. Ayşe Çatal 10:00–10:30 arasında başka bir randevuda. 'Kısırlaştırma' 120 dakika sürdüğü için 09:00–11:00 aralığı
> bu randevuyla çakışıyor. O gün için boş saatler: 10:30, 10:45, 11:00, 11:15, 11:30.

Randevu **değiştirilirken** de aynı kurallar (`DogrulaAsync`) uygulanır; randevu yalnızca kendi eski saatiyle çakışmış sayılmaz.
Aynı anda gelen iki isteğin aynı saati kapmaması için oluşturma ve değiştirme işlemleri `SemaphoreSlim` ile sıraya alınır.
Uygun saatler (`UygunSaatleriGetirAsync`) hekimin çalışma aralıkları 15 dakikalık adımlarla taranarak, aynı kurallarla hesaplanır.

---

## 8. Ekran Görüntüleri

| | |
|---|---|
| **Ana sayfa**<br/>![Ana sayfa](docs/ekran/ana-sayfa.png) | **Yönetim paneli**<br/>![Yönetim paneli](docs/ekran/admin-panel.png) |
| **Hizmetler**<br/>![Hizmetler](docs/ekran/hizmetler.png) | **Veterinerler**<br/>![Veterinerler](docs/ekran/veterinerler.png) |
| **Hekim çalışma saatleri**<br/>![Müsaitlik](docs/ekran/musaitlik.png) | **Evcil hayvan ve randevu geçmişi**<br/>![Evcil hayvan](docs/ekran/evcil-hayvan-detay.png) |
| **Randevu al – uygun saatler**<br/>![Randevu al](docs/ekran/randevu-al.png) | **Uygun olmayan saat uyarısı**<br/>![Çakışma](docs/ekran/randevu-cakisma.png) |
| **Üye – randevularım**<br/>![Randevularım](docs/ekran/randevularim.png) | **Veteriner – onay bekleyen randevular**<br/>![Randevular](docs/ekran/randevular-veteriner.png) |
| **Randevu detayı ve muayene notu**<br/>![Randevu detay](docs/ekran/randevu-detay.png) | **Hizmet raporu (REST API)**<br/>![Rapor](docs/ekran/rapor.png) |
| **REST API cevabı** (`/api/veterinerler/uygun`)<br/>![API](docs/ekran/api-ornek.png) | |

---

## 9. REST API

Tüm uçlar entity yerine **DTO** döndürür (`Models/Dto`). Hatalar standart `ProblemDetails` (RFC 7807) gövdesiyle,
Türkçe açıklamayla döner. Kimlik doğrulama: tarayıcıda çerez, diğer istemcilerde `Authorization: Bearer vk_...`
(kullanıcının MCP token'ı). Giriş yapılmadan korumalı uca gelinirse **401**, yetki yoksa **403** döner.

| Metot | Uç | Açıklama | Yetki | Kodlar |
|---|---|---|---|---|
| GET | `/api/hizmetler?maksUcret=1000` | Hizmetler (LINQ filtresi) | – | 200 |
| GET | `/api/hizmetler/{id}` | Tek hizmet | – | 200, 404 |
| GET | `/api/veterinerler?uzmanlik=&hizmetId=` | **Tüm veteriner hekimler**, uzmanlık ve hizmete göre filtre | – | 200 |
| GET | `/api/veterinerler/{id}` | Tek hekim | – | 200, 404 |
| GET | `/api/veterinerler/uygun?hizmetId=&tarih=` | **Belirli tarihte, seçilen hizmet için uygun hekimler** ve boş saatleri | – | 200, 400, 404 |
| GET | `/api/evcilhayvanlar/{id}/asilar` | **Aşı geçmişi ve yaklaşan aşılar** | Giriş | 200, 401, 404 |
| GET | `/api/randevular?durum=&baslangic=&bitis=` | Kullanıcının randevuları (LINQ filtreleri) | Giriş | 200, 400, 401 |
| GET | `/api/randevular/{id}` | Tek randevu | Giriş | 200, 401, 404 |
| POST | `/api/randevular` | Randevu oluştur | Üye / Admin | **201**, 400, 401, 404, **409** |
| PUT | `/api/randevular/{id}` | Hizmet / hekim / tarih-saat değiştir (aynı kurallar, tekrar onaya düşer) | Sahip / Admin | 200, 400, 401, 404, 409 |
| DELETE | `/api/randevular/{id}` | Randevuyu kalıcı sil | Admin | 204, 401, 404 |
| PATCH | `/api/randevular/{id}/durum` | Onayla / reddet / iptal et | Giriş | 204, 400, 401, 404 |
| GET | `/api/raporlar/hizmetler?baslangic=&bitis=` | **Hizmet türüne göre randevu sayısı ve ciro** | Admin | 200, 400, 401, 403 |

**LINQ kullanımı:** Veteriner ve randevu filtreleri veritabanında SQL `WHERE` olarak çalışır
(`Where(v => v.Hizmetler.Any(h => h.Id == hizmetId))` gibi). Rapor, `GroupBy` ile hizmet bazında özetlenir.
API'nin arayüzde kullanıldığı yer: **Yönetim Paneli → Raporlar** sayfası verilerini JavaScript `fetch` ile
`/api/raporlar/hizmetler` ucundan alır.

Tüm istekler `VeterinerKlinigi.Web/VeterinerKlinigi.Web.http` dosyasında hazırdır (Visual Studio'da "İstek gönder").

### Örnek 1 – Uygun hekim ve saatler

```http
GET https://localhost:7103/api/veterinerler/uygun?hizmetId=1&tarih=2026-12-21
```

```http
HTTP/1.1 200 OK
Content-Type: application/json; charset=utf-8
```

```json
{
  "hizmetId": 1,
  "hizmetAdi": "Genel Muayene",
  "sureDakika": 30,
  "tarih": "2026-12-21",
  "veterinerler": [
    { "veterinerId": 3, "veterinerAdi": "Dr. Ayça Demir", "saatler": ["09:00", "09:15", "09:30", "…", "16:30"] },
    { "veterinerId": 1, "veterinerAdi": "Dr. Ayşe Çatal", "saatler": ["09:00", "09:15", "09:30", "…", "16:30"] },
    { "veterinerId": 2, "veterinerAdi": "Dr. Hacer Akçe", "saatler": ["09:00", "09:15", "09:30", "…", "16:30"] }
  ]
}
```

### Örnek 2 – Randevu oluşturma ve çakışma

```http
POST https://localhost:7103/api/randevular
Authorization: Bearer vk_...
Content-Type: application/json

{ "evcilHayvanId": 1, "hizmetId": 3, "veterinerId": 1, "baslangic": "2026-12-21T09:00:00" }
```

Saat uygunsa `201 Created` (ve `Location: /api/randevular/{id}` başlığı), dolu ise:

```http
HTTP/1.1 409 Conflict
Content-Type: application/problem+json
```

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.10",
  "title": "Çakışma",
  "status": 409,
  "detail": "Dr. Ayşe Çatal 10:00–10:30 arasında başka bir randevuda. 'Kısırlaştırma' 120 dakika sürdüğü için 09:00–11:00 aralığı bu randevuyla çakışıyor. O gün için boş saatler: 10:30, 10:45, 11:00, 11:15, 11:30."
}
```

---

## 10. Yapay Zekâ Entegrasyonu – MCP Sunucusu

Uygulama, resmî **ModelContextProtocol.AspNetCore** paketiyle `/mcp` adresinde bir MCP sunucusu (Streamable HTTP,
stateless) çalıştırır. MCP, yapay zekâ asistanlarının uygulamaların işlevlerini **araç** olarak çağırmasını sağlayan bir
protokoldür: asistan hangi aracın gerektiğine karar verir, işi uygulamanın servis katmanı yapar.

### Araçlar (`Mcp/VeterinerMcpAraclari.cs`)

| Araç | Tür | Açıklama | Kullandığı servis |
|---|---|---|---|
| `uygun_saatler(hizmet, tarih, veterinerId?)` | okur | O gün boş olan hekim ve saatler | `RandevuService.UygunSaatleriGetirAsync` |
| `asi_takvimi(hayvanAdi)` | okur | Geçmiş ve yaklaşan aşılar | `AsiService.TakvimGetirAsync` |
| `randevu_olustur(hayvan, hizmet, veterinerId, tarih, saat)` | **yazar** | "Bekliyor" durumunda randevu; çakışma varsa nedenini açıklar | `RandevuService.OlusturAsync` |
| `hizmetleri_listele()` | okur | Hizmetler, süreler, ücretler | – |
| `evcil_hayvanlarim()` | okur | Kullanıcının hayvanları | `YetkiYardimci` |
| `randevularim()` | okur | Yaklaşan randevular | `RandevuService.GorulebilirRandevular` |

- Araçlar MVC sayfaları ve REST API ile **aynı servis katmanını** kullanır; iş kuralları tek yerde yazılıdır.
- Hizmet ve hayvan **adla** verilebilir ("Genel Muayene", "Pamuk"); asistanın id bilmesi gerekmez.
- Kural ihlallerinde araç `McpException` ile açıklayıcı bir hata döner; asistan bunu kullanıcıya iletir.

### Yetkilendirme

- Her kullanıcı uygulamada **Asistan Bağlantısı** sayfasından kişisel bir token (`vk_...`) oluşturur. Token yalnızca
  oluşturulduğu anda bir kez gösterilir; veritabanında token'ın kendisi değil **SHA-256 özeti** saklanır ve token
  istenildiği an iptal edilebilir.
- İstemci her istekte `Authorization: Bearer vk_...` başlığını gönderir. `McpTokenHandler` token'ı doğrular ve kullanıcıyı
  rolleriyle birlikte tanır. `/mcp` ucu `RequireAuthorization("Mcp")` ile korunur; token yoksa **401** döner.
- Araçlar sadece token sahibinin verisini döndürür: üye A'nın token'ıyla `asi_takvimi("Pamuk")` çalışır, üye B'nin
  token'ıyla *"'Pamuk' adında bir evcil hayvan bulunamadı"* döner.

### Bağlanma

| İstemci | Ayar |
|---|---|
| **MCP Inspector** | `npx @modelcontextprotocol/inspector` → Streamable HTTP, URL `http://localhost:5233/mcp`, Custom Header `Authorization: Bearer vk_...` |
| **VS Code (Copilot Chat)** | Depodaki `.vscode/mcp.json` hazırdır; token çalışırken sorulur |
| **Claude Desktop** | `npx mcp-remote http://localhost:5233/mcp --header "Authorization:${AUTH_HEADER}"` (ayrıntı uygulamadaki Asistan Bağlantısı sayfasında) |

### MCP Inspector ile araç çağrıları

| | |
|---|---|
| **Araç listesi**<br/>![MCP araçları](docs/ekran/mcp-araclar.png) | **asi_takvimi("Pamuk")**<br/>![asi_takvimi](docs/ekran/mcp-asi-takvimi.png) |
| **randevu_olustur – başarılı**<br/>![randevu_olustur](docs/ekran/mcp-randevu-olustur.png) | **randevu_olustur – çakışma açıklaması**<br/>![çakışma](docs/ekran/mcp-cakisma.png) |

### Örnek JSON-RPC çağrısı

```http
POST http://localhost:5233/mcp
Authorization: Bearer vk_...
Content-Type: application/json
Accept: application/json, text/event-stream

{ "jsonrpc": "2.0", "id": 2, "method": "tools/call",
  "params": { "name": "asi_takvimi", "arguments": { "hayvanAdi": "Pamuk" } } }
```

---

## 11. Proje Yapısı

```
VeterinerKlinigi/
├── README.md
├── docs/ekran/                     # README ekran görüntüleri
├── .vscode/mcp.json                # VS Code MCP istemci ayarı (token içermez)
└── VeterinerKlinigi.Web/
    ├── Program.cs                  # servisler, kimlik doğrulama şemaları, MCP, CORS
    ├── VeterinerKlinigi.Web.http   # REST API ve MCP örnek istekleri
    ├── Controllers/                # MVC: Admin, Hizmetler, Klinikler, Veterinerler,
    │   │                           #      EvcilHayvanlar, AsiKayitlari, Randevular, Raporlar, McpErisim
    │   └── Api/                    # REST API controller'ları
    ├── Services/                   # RandevuService, AsiService, McpTokenService, KullaniciBaglami
    ├── Mcp/                        # MCP araçları ve Bearer token doğrulayıcısı
    ├── Models/                     # Entity'ler
    │   ├── ViewModels/             # Form / sayfa modelleri
    │   └── Dto/                    # API DTO'ları ve dönüşümler
    ├── Helpers/                    # Yetki, gün adları, aşı durumu, rozetler
    ├── Data/                       # DbContext, Migrations, SeedData, Türkçe hata mesajları
    ├── Areas/Identity/             # Türkçeleştirilmiş giriş / kayıt sayfaları
    └── Views/                      # Razor görünümleri (Bootstrap 5)
```
