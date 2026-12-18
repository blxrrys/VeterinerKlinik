# Veteriner Kliniği Randevu ve Hasta Takip Sistemi

- **Öğrenci numarası:** B211210571
- **Adı soyadı:** Uğur Aliosmanoğlu
- **Ders grubu:** 1B
- **GitHub:** https://github.com/blxrrys/VeterinerKlinik

## Proje hakkında

Bu proje, ASP.NET Core MVC ile yazılmış bir veteriner kliniği web uygulamasıdır. Hayvan sahipleri üye olur, evcil hayvanlarını kaydeder ve randevu alır. Veteriner hekimler kendi randevularını onaylar veya reddeder, tamamlanan randevulara muayene notu girer. Yönetici klinik bilgilerini, hizmetleri ve hekimleri yönetir.

Uygulama ayrıca bir MCP (Model Context Protocol) sunucusu içerir. Bir yapay zekâ asistanı bu sunucu üzerinden boş saatleri sorabilir, bir hayvanın aşı takvimini görebilir ve randevu oluşturabilir.

## Kullanılan teknolojiler

- ASP.NET Core MVC (.NET 10)
- C#
- SQLite
- Entity Framework Core (Code First, Migration) ve LINQ
- ASP.NET Core Identity
- ModelContextProtocol.AspNetCore (MCP C# SDK)
- Bootstrap 5, HTML5, CSS3, JavaScript, jQuery

## Çalıştırma

```powershell
dotnet run
```

Uygulama `http://localhost:5122` adresinde açılır. İlk çalıştırmada veritabanı oluşturulur ve örnek veriler eklenir.

| Rol | E-posta | Şifre |
| --- | --- | --- |
| Admin | B211210571@sakarya.edu.tr | sau |
| Veteriner | veteriner@sakarya.edu.tr | sau |
| Veteriner | veteriner2@sakarya.edu.tr | sau |
| Üye | uye@sakarya.edu.tr | sau |

## Özellikler

- Klinik bilgileri ve çalışma saatleri yönetilir.
- Hizmetler süre ve ücretleriyle tanımlanır (muayene, aşı, kısırlaştırma, diş temizliği, tıraş ve bakım).
- Hekimlerin uzmanlık alanları, verebildikleri hizmetler ve müsaitlik saatleri tutulur.
- Üyeler birden fazla evcil hayvan kaydedebilir; tür, ırk, doğum tarihi, kilo ve isteğe bağlı fotoğraf tutulur.
- Her hayvan için aşı kayıtları (aşı adı, yapıldığı tarih, sonraki doz) tutulur.
- Randevu alınırken hekimin müsaitliği, kliniğin çalışma saatleri ve önceki randevular kontrol edilir. Hizmet süresi çakışma hesabına dahildir.
- Randevular **Bekliyor** durumunda oluşur. Admin veya ilgili veteriner onaylar ya da reddeder.
- Onaylanan randevu tamamlanırken veteriner muayene notu girer.
- Hizmet, Veteriner, Evcil Hayvan, Aşı Kaydı ve Randevu için ekleme, listeleme, güncelleme ve silme işlemleri vardır.
- Formlarda hem tarayıcıda hem sunucuda doğrulama yapılır.

## Yetkilendirme

Sistemde üç rol vardır: **Admin**, **Veteriner** ve **Uye**.

- Üye yalnızca kendi hayvanlarını, aşılarını ve randevularını görür.
- Veteriner yalnızca kendisine ait randevuları görür ve yönetir.
- Admin tüm kayıtları görür ve yönetir.

Bir üye adres çubuğundaki numarayı değiştirerek başka bir üyenin hayvanını veya randevusunu açmaya çalışırsa kayıt bulunamadı cevabı alır.

## Veritabanı modeli

```mermaid
erDiagram
    ApplicationUser ||--o{ Pet : "sahibi"
    ApplicationUser ||--o| Veterinarian : "hesabı"
    Clinic ||--o{ ClinicService : "sunar"
    Clinic ||--o{ Veterinarian : "çalıştırır"
    Veterinarian ||--o{ VeterinarianAvailability : "müsaitlik"
    Veterinarian ||--o{ VeterinarianService : "verir"
    ClinicService ||--o{ VeterinarianService : "verilir"
    Pet ||--o{ VaccinationRecord : "aşıları"
    Pet ||--o{ Appointment : "randevuları"
    ClinicService ||--o{ Appointment : "hizmet"
    Veterinarian ||--o{ Appointment : "hekim"
    Appointment ||--o| ExaminationNote : "muayene notu"

    Clinic {
        int Id
        string Name
        time OpenTime
        time CloseTime
    }
    ClinicService {
        int Id
        string Name
        int DurationMinutes
        decimal Price
    }
    Veterinarian {
        int Id
        string FullName
        string Specialty
    }
    VeterinarianAvailability {
        int Id
        int DayOfWeek
        time StartTime
        time EndTime
    }
    Pet {
        int Id
        string Name
        string Species
        string Breed
        date BirthDate
        decimal WeightKg
    }
    VaccinationRecord {
        int Id
        string VaccineName
        date AppliedDate
        date NextDoseDate
    }
    Appointment {
        int Id
        datetime StartAt
        datetime EndAt
        int DurationMinutes
        decimal Price
        string Status
    }
    ExaminationNote {
        int Id
        string Note
        datetime CreatedAt
    }
```

## İş kuralları

Randevu, müsaitlik ve aşı takvimi kuralları tek bir sınıfta yazılmıştır: `Services/KlinikIslemleri.cs`. MVC sayfaları, REST API ve MCP araçları aynı sınıfı kullanır.

## REST API

| Yöntem | Adres | Açıklama | Yetki |
| --- | --- | --- | --- |
| GET | `/api/veterinarians` | Tüm hekimleri listeler | Herkes |
| GET | `/api/veterinarians/available?serviceId=1&date=2026-12-22` | Seçilen gün ve hizmet için boş hekim saatleri | Herkes |
| GET | `/api/pets/{id}/vaccinations` | Hayvanın geçmiş ve yaklaşan aşıları | Giriş gerekir |
| GET | `/api/reports/services` | Hizmete göre randevu sayısı ve ciro | Admin |
| POST | `/api/appointments` | Bekliyor durumunda randevu oluşturur | Giriş gerekir |

API, veritabanı nesnelerini doğrudan döndürmez; yalnızca gereken alanları döndürür. Kullanılan durum kodları: 200, 201, 400, 401, 404.

Örnek istek:

```http
GET /api/veterinarians
```

Örnek cevap (`200 OK`):

```json
[
  {
    "id": 1,
    "fullName": "Ayşe Demir",
    "specialty": "Küçük hayvan",
    "hizmetler": ["Muayene", "Aşı", "Kısırlaştırma", "Diş temizliği", "Tıraş ve bakım"]
  },
  {
    "id": 2,
    "fullName": "Mehmet Kaya",
    "specialty": "Cerrahi",
    "hizmetler": ["Muayene", "Kısırlaştırma"]
  }
]
```

Örnek istek:

```http
GET /api/veterinarians/available?serviceId=1&date=2026-12-22
```

Örnek cevap (`200 OK`, kısaltılmış):

```json
[
  {
    "veterinarianId": 1,
    "veterinarianName": "Ayşe Demir",
    "saatler": ["2026-12-22T09:00:00", "2026-12-22T09:15:00", "2026-12-22T09:30:00"]
  }
]
```

Var olmayan bir hizmet için `404 Not Found`, giriş yapmadan aşı bilgisi istenirse `401 Unauthorized` döner.

## MCP sunucusu

MCP adresi: `http://localhost:5122/mcp`

| Araç | Ne yapar |
| --- | --- |
| `uygun_saatler(hizmetId, tarih)` | O gün boş olan hekimleri ve saatleri listeler |
| `asi_takvimi(hayvanAdi)` | Hayvanın geçmiş ve yaklaşan aşılarını döner |
| `randevu_olustur(hayvanId, hizmetId, hekimId, baslangic)` | Bekliyor durumunda randevu oluşturur; çakışma varsa nedenini açıklar |

MCP adresi giriş olmadan çalışmaz. Her kullanıcının **Hesabım** sayfasında bir MCP anahtarı vardır. MCP istemcisi bu anahtarı şu başlıkla gönderir:

```text
Authorization: Bearer ANAHTAR
```

Araçlar yalnızca o kullanıcının görebileceği verileri döndürür.

### MCP Inspector ile deneme

```powershell
npx.cmd @modelcontextprotocol/inspector
```

Inspector’da **streamable-http** seçilir, adres olarak `http://localhost:5122/mcp` yazılır ve **Custom Headers** bölümüne `Authorization` başlığı eklenir.

`asi_takvimi` aracının Pamuk için cevabı:

![MCP Inspector asi_takvimi sonucu](docs/mcp-asi-takvimi.png)

## Ekran görüntüleri

Ana sayfa:

![Ana sayfa](docs/ana-sayfa.png)

Üyenin randevu listesi:

![Randevular](docs/randevular.png)

Hekimin çalışmadığı bir güne randevu alınmak istendiğinde çıkan uyarı:

![Randevu uyarısı](docs/randevu-uyari.png)
