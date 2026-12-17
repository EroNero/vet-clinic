# Veteriner Kliniği Randevu ve Hasta Takip Sistemi

- **Öğrenci Numarası:** b241210003
- **Adı Soyadı:** Eren K.
- **Ders Grubu:** 1B
- **GitHub:** https://github.com/EroNero/vet-clinic

## 1. Proje Tanıtımı

Bu proje, Web Programlama dersi için **ASP.NET Core MVC (.NET 10)** ile geliştirilmiş bir veteriner kliniği randevu ve hasta takip sistemidir.

- Admin, kliniğin **hizmetlerini** (süre ve ücretiyle) ve **veteriner hekimleri** (uzmanlık alanı, verdiği hizmetler, haftalık çalışma saatleri) tanımlar.
- Hayvan sahipleri üye olur, **evcil hayvanlarını** ve **aşı kayıtlarını** yönetir.
- Üye; hayvanını, hizmeti ve tarihi seçer, sistem o gün **boş olan hekimleri ve saatleri** listeler. Hekimin mesaisi, hizmet süresi ve mevcut randevular dikkate alınır; çakışma varsa randevu oluşturulmaz ve nedeni gösterilir.
- Randevu **"Bekliyor"** durumunda oluşur; ilgili veteriner veya admin **onaylar / reddeder**. Hekim, onaylanan randevuyu **muayene notu** girerek tamamlar.
- **REST API** ile hekim listesi, uygun hekimler, aşı geçmişi ve hizmet bazlı ciro raporu alınabilir.
- **MCP sunucusu** sayesinde bir yapay zekâ asistanı (Claude, VS Code vb.) uygulamanın araçlarını çağırabilir. Örneğin *"Pamuk'un bir sonraki aşısı ne zaman?"* sorusunun cevabı doğrudan bu uygulamadan gelir.

### Roller ve yetkiler

| Rol | Yapabildikleri |
|---|---|
| **Admin** | Hizmet, veteriner ve çalışma saati CRUD; veterinere giriş hesabı açma; tüm hayvanları ve randevuları görme; randevu onaylama/reddetme/silme |
| **Veteriner** | Sadece **kendi** randevularını görme, onaylama/reddetme, muayene notu girme |
| **Üye** (hayvan sahibi) | Sadece **kendi** hayvanları ve aşı kayıtları üzerinde CRUD; randevu alma ve bekleyen randevuyu iptal etme |

Bir üye, adres çubuğunda id değiştirerek başka bir üyenin hayvanını, aşı kaydını veya randevusunu göremez; bu durumda **404** döner. Tüm sorgular, giriş yapan kullanıcıya göre filtrelenen tek bir metottan (`ErisilebilirHayvanlar()`, `ErisilebilirRandevular()`) başlar.

### Hazır hesaplar

Uygulama ilk açılışta veritabanını oluşturur ve örnek verileri ekler (5 hizmet, 2 hekim, hafta içi 09:00–17:00 çalışma saatleri).

| Rol | E-posta | Şifre |
|---|---|---|
| Admin | b241210003@sakarya.edu.tr | sau |
| Veteriner | ayse@klinik.com | 123 |
| Veteriner | mehmet@klinik.com | 123 |
| Üye | Siteden "Kayıt Ol" ile oluşturulur | |

### Kurulum ve çalıştırma

```bash
git clone https://github.com/EroNero/vet-clinic.git
cd vet-clinic/VeterinerKlinigi
dotnet run
```

Uygulama `http://localhost:5101` adresinde açılır. SQLite veritabanı (`app.db`) ilk çalıştırmada migration'larla otomatik oluşturulur.

## 2. Kullanılan Teknolojiler

- ASP.NET Core MVC (.NET 10), C#
- Entity Framework Core (Code First, Migration), LINQ
- SQLite
- ASP.NET Core Identity (rol bazlı yetkilendirme)
- ModelContextProtocol.AspNetCore (MCP C# SDK)
- Bootstrap 5, HTML5, CSS3, JavaScript, jQuery (jQuery Validation ile istemci tarafı doğrulama)

### Proje yapısı

```
VeterinerKlinigi/
├── Models/        Varlıklar (Hizmet, Veteriner, Musaitlik, EvcilHayvan, AsiKaydi, Randevu, Kullanici), ViewModel'ler, DTO'lar
├── Data/          ApplicationDbContext, migration'lar, başlangıç verileri
├── Services/      İş kuralları: RandevuServisi (uygun saat, çakışma), AsiServisi (aşı takvimi)
├── Controllers/   MVC controller'ları
│   └── Api/       REST API controller'ları
├── Mcp/           MCP araçları (KlinikAraclari)
└── Views/         Razor görünümleri
```

MVC sayfaları, REST API ve MCP araçları **aynı servis katmanını** (`Services/`) kullanır; randevu kuralları tek yerde yazılmıştır.

### Doğrulama (validation)

Model sınıflarındaki `[Required]`, `[Range]`, `[StringLength]`, `[EmailAddress]`, `[Compare]` gibi kurallar hem **istemci** tarafında (jQuery Validation, sayfa gönderilmeden) hem **sunucu** tarafında (`ModelState.IsValid`) çalışır. Tarih kontrolleri (doğum tarihi gelecekte olamaz, sonraki doz yapıldığı tarihten sonra olmalı, mesai bitişi başlangıçtan sonra olmalı) ve randevu kuralları sunucuda kontrol edilir.

## 3. Veritabanı Modeli (ER Diyagramı)

```mermaid
erDiagram
    KULLANICI ||--o{ EVCIL_HAYVAN : "sahibidir"
    KULLANICI |o--o| VETERINER : "giriş hesabı"
    VETERINER }o--o{ HIZMET : "verebilir"
    VETERINER ||--o{ MUSAITLIK : "çalışma saatleri"
    EVCIL_HAYVAN ||--o{ ASI_KAYDI : "aşıları"
    EVCIL_HAYVAN ||--o{ RANDEVU : ""
    VETERINER ||--o{ RANDEVU : ""
    HIZMET ||--o{ RANDEVU : ""

    KULLANICI {
        string Id PK
        string AdSoyad
        string Email
        string McpAnahtari
    }
    HIZMET {
        int Id PK
        string Ad
        int SureDakika
        decimal Ucret
    }
    VETERINER {
        int Id PK
        string AdSoyad
        string UzmanlikAlani
        string KullaniciId FK
    }
    MUSAITLIK {
        int Id PK
        int VeterinerId FK
        int Gun
        time BaslangicSaati
        time BitisSaati
    }
    EVCIL_HAYVAN {
        int Id PK
        string Ad
        string Tur
        string Irk
        date DogumTarihi
        double Kilo
        string SahipId FK
    }
    ASI_KAYDI {
        int Id PK
        int EvcilHayvanId FK
        string AsiAdi
        date YapildigiTarih
        date SonrakiDozTarihi
    }
    RANDEVU {
        int Id PK
        int EvcilHayvanId FK
        int VeterinerId FK
        int HizmetId FK
        datetime Baslangic
        datetime Bitis
        decimal Ucret
        int Durum
        string MuayeneNotu
    }
```

- **Veteriner ↔ Hizmet** çoka çok ilişkidir; EF Core ara tabloyu (`HizmetVeteriner`) otomatik oluşturur.
- **Randevu**'da `Bitis` (başlangıç + hizmet süresi) ve `Ucret` (randevu anındaki ücret) ayrıca saklanır; böylece çakışma kontrolü basitleşir ve hizmet fiyatı değişse de eski randevular etkilenmez.
- Randevusu olan bir hekim veya hizmet silinemez (`DeleteBehavior.Restrict`).
- Kullanıcı ve rol tabloları ASP.NET Core Identity tarafından oluşturulur (`AspNetUsers`, `AspNetRoles`, `AspNetUserRoles`).

## 4. Ekran Görüntüleri

<!-- Ekran görüntülerini docs/ekran-goruntuleri klasörüne aşağıdaki adlarla kaydedin -->

| | |
|---|---|
| **Ana sayfa** ![Ana sayfa](docs/ekran-goruntuleri/01-ana-sayfa.png) | **Admin paneli** ![Admin paneli](docs/ekran-goruntuleri/02-admin-paneli.png) |
| **Veteriner ve çalışma saatleri** ![Veteriner](docs/ekran-goruntuleri/03-veteriner-detay.png) | **Evcil hayvan ve aşı kayıtları** ![Evcil hayvan](docs/ekran-goruntuleri/04-hayvan-detay.png) |
| **Randevu alma (uygun saatler)** ![Randevu al](docs/ekran-goruntuleri/05-randevu-al.png) | **Çakışma uyarısı** ![Çakışma](docs/ekran-goruntuleri/06-cakisma.png) |
| **Veteriner randevu onayı** ![Onay](docs/ekran-goruntuleri/07-veteriner-onay.png) | **Form doğrulama** ![Validation](docs/ekran-goruntuleri/08-validation.png) |

## 5. REST API

Tüm uçlar JSON döndürür ve entity yerine **DTO** kullanır. Yetki gerektiren uçlar tarayıcı oturumu (cookie) ile ya da profil sayfasından alınan anahtarla (`Authorization: Bearer <anahtar>`) çağrılabilir.

| Yöntem | Uç | Yetki | Açıklama | Kodlar |
|---|---|---|---|---|
| GET | `/api/veterinerler?uzmanlik=` | Herkes | Tüm hekimler, uzmanlığa göre filtre | 200 |
| GET | `/api/veterinerler/uygun?hizmetId=&tarih=` | Herkes | Belirli tarihte, seçilen hizmet için uygun hekimler ve boş saatler | 200, 400, 404 |
| GET | `/api/evcilhayvanlar/{id}/asilar` | Üye (kendi hayvanı), Admin | Aşı geçmişi ve yaklaşan aşılar | 200, 401, 403, 404 |
| GET | `/api/raporlar/hizmetler?baslangic=&bitis=` | Admin | Hizmet türüne göre randevu sayısı ve ciro | 200, 400, 401, 403 |
| GET | `/api/randevular?durum=` | Giriş yapmış | Rolüne göre görebildiği randevular | 200, 401 |
| GET | `/api/randevular/{id}` | Giriş yapmış | Tek randevu | 200, 401, 404 |
| POST | `/api/randevular` | Üye | Randevu oluşturur (Bekliyor) | 201, 400, 401, 403 |

LINQ örnekleri: `Where` + `Contains` (uzmanlık filtresi), `Select` ile DTO dönüşümü, `GroupBy` + `Count` + `Sum` (ciro raporu, SQL'de `GROUP BY` olarak çalışır), `OrderBy` / `OrderByDescending`.

### Örnek istek / cevap

**Uygun hekimler**

```http
GET /api/veterinerler/uygun?hizmetId=1&tarih=2026-12-21
```

```json
200 OK
[
  { "veterinerId": 1, "veterinerAdi": "Dr. Ayşe Yılmaz", "bosSaatler": ["09:00", "09:30", "10:00", "..."] },
  { "veterinerId": 2, "veterinerAdi": "Dr. Mehmet Demir", "bosSaatler": ["09:00", "09:30", "10:00", "..."] }
]
```

**Randevu oluşturma**

```http
POST /api/randevular
Authorization: Bearer <anahtar>
Content-Type: application/json

{ "evcilHayvanId": 1, "veterinerId": 1, "hizmetId": 1, "baslangic": "2026-12-21T11:00:00" }
```

```json
201 Created
Location: /api/randevular/5

{ "id": 5, "hayvanAdi": "Pamuk", "hizmetAdi": "Genel Muayene", "veterinerAdi": "Dr. Ayşe Yılmaz",
  "baslangic": "2026-12-21T11:00:00", "bitis": "2026-12-21T11:30:00", "ucret": 500,
  "durum": "Bekliyor", "muayeneNotu": null }
```

Aynı istek tekrar gönderilirse:

```json
400 Bad Request
{ "mesaj": "Dr. Ayşe Yılmaz 11:00 - 11:30 arasında başka bir randevuda." }
```

**Hizmet ciro raporu (Admin)**

```http
GET /api/raporlar/hizmetler?baslangic=2026-12-01&bitis=2026-12-31
```

```json
200 OK
[ { "hizmetAdi": "Genel Muayene", "randevuSayisi": 2, "ciro": 500 } ]
```

## 6. MCP (Model Context Protocol) Sunucusu

Uygulama, `/mcp` adresinde bir MCP sunucusu (HTTP) yayınlar. Bir yapay zekâ asistanı bu araçları çağırarak kliniğin verilerine **kullanıcı adına** erişir.

| Araç | Açıklama | Tür |
|---|---|---|
| `hizmetleri_listele()` | Hizmetler (id, süre, ücret) ve her hizmeti veren hekimler | Okuma |
| `uygun_saatler(hizmetId, tarih)` | O gün boş olan hekim ve saatler | Okuma |
| `asi_takvimi(hayvanAdi)` | Evcil hayvanın aşı geçmişi ve yaklaşan aşıları | Okuma |
| `randevu_olustur(hayvanAdi, hizmetId, veterinerId, baslangic)` | "Bekliyor" durumunda randevu oluşturur; çakışma varsa nedenini açıklar | **Yazma** |

- Araçlar MVC sayfaları ve REST API ile **aynı servisleri** (`RandevuServisi`, `AsiServisi`) kullanır.
- **Yetkilendirme:** Her kullanıcı, profil sayfasından kendine ait bir erişim anahtarı oluşturur. MCP istemcisi bu anahtarı `Authorization: Bearer <anahtar>` başlığıyla gönderir. Anahtarsız istekler **401** alır; araçlar yalnızca anahtar sahibinin hayvanlarını görür.

### Bağlanma

1. Uygulamayı çalıştırın, üye olarak giriş yapın, **Profil** sayfasından anahtar oluşturun.
2. MCP istemcisine sunucuyu ekleyin:
   - **MCP Inspector:** `npx @modelcontextprotocol/inspector` → Transport: *Streamable HTTP*, URL: `http://localhost:5101/mcp`, Header: `Authorization: Bearer <anahtar>`
   - **Claude Code:** `claude mcp add --transport http klinik http://localhost:5101/mcp --header "Authorization: Bearer <anahtar>"`

### Örnek

> **Kullanıcı:** Pamuk'un bir sonraki aşısı ne zaman?
>
> **Asistan** `asi_takvimi("Pamuk")` aracını çağırır → *"Yaklaşan aşılar: Kuduz: 15.01.2027"*

![MCP araç çağrısı](docs/ekran-goruntuleri/09-mcp.png)
