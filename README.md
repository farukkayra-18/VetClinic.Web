# Veteriner Kliniği Randevu ve Hasta Takip Sistemi

- **Öğrenci Numarası:** B241210039
- **Ad Soyad:** Faruk Kayra Çakmak
- **Ders Grubu:** [1. Öğretim / B Grubu]
- **GitHub Bağlantısı:** https://github.com/farukkayra-18/VetClinic.Web

## 1. Proje Tanıtımı

Bu proje, Sakarya Üniversitesi Web Programlama dersi kapsamında **ASP.NET Core MVC (.NET 10 LTS)**, **Entity Framework Core (Code First + SQLite)**, **ASP.NET Core Identity** ve resmi **ModelContextProtocol.AspNetCore** C# SDK’sı kullanılarak geliştirilmiş uçtan uca bir **Veteriner Kliniği Randevu ve Hasta Takip Sistemi**dir.

Projenin temel mimari ilkesi, **MVC sayfaları**, **REST API uçları** ve **MCP (Model Context Protocol) araçlarının** aynı ortak servis katmanını (`IAvailabilityService`, `IAppointmentService`, `IVaccinationService`, `IReportService`) kullanmasıdır. Böylece süre bazlı randevu çakışma kontrolü, ücret/süre snapshot kaydı ve IDOR sahiplik doğrulaması tek bir merkezde çalışır.

### Roller ve Yetki Ayrımı
- **Admin:** Klinik, hizmet (süre/ücret/aktiflik) ve veteriner hekim (uzmanlık alanı, verebildiği hizmetler, otomatik hesap oluşturma, haftalık müsaitlik) yönetimini yapar; tüm klinik randevularını izleyip onaylayabilir/reddedebilir ve REST API üzerinden klinik/tarih filtreli ciro raporlarını görüntüler.
- **Veteriner (`Veterinarian`):** Kendi müsaitlik saatlerini yönetir, yalnızca kendisine atanan randevuları onaylar veya reddeder, günü gelen onaylı randevular için muayene notu girer (isteğe bağlı olarak aynı ekranda aşı kaydı oluşturur) ve aşı kayıtlarını/hasta geçmişlerini yönetir.
- **Üye (`Member` — Hayvan Sahibi):** Yalnızca kendi evcil hayvanlarını (opsiyonel fotoğraf yüklemeli, IDOR korumalı) yönetir, veterinerin girdiği aşı karnesini salt okunur izler, ileri tarihli uygun saatlerden randevu alır ve kişisel MCP anahtarıyla yapay zekâ istemcileri üzerinden kendi verilerine güvenli şekilde erişir.

### Kullanılan Teknolojiler
- ASP.NET Core MVC (.NET 10 LTS) & C#
- Entity Framework Core (Code First, Migration, LINQ) & SQLite
- ASP.NET Core Identity (Rol Bazlı Yetkilendirme + Özel `McpApiKey` Şeması)
- `ModelContextProtocol.AspNetCore` (Streamable HTTP MCP Sunucusu)
- Bootstrap 5, HTML5, CSS3, JavaScript (`fetch` API), jQuery Validation

## 2. Veritabanı Modeli (ER Diyagramı)

```mermaid
erDiagram
    ApplicationUser {
        string Id PK
        string FullName
        string Email
        string McpApiKeyHash
    }
    Clinic {
        int Id PK
        string Name
        string Address
        string Phone
        time OpeningTime
        time ClosingTime
    }
    Service {
        int Id PK
        int ClinicId FK
        string Name
        int DurationMinutes
        decimal Price
        bool IsActive
    }
    Veterinarian {
        int Id PK
        int ClinicId FK
        string UserId FK
        string FullName
        string Specialization
    }
    VeterinarianService {
        int VeterinarianId PK,FK
        int ServiceId PK,FK
    }
    VeterinarianAvailability {
        int Id PK
        int VeterinarianId FK
        int DayOfWeek
        time StartTime
        time EndTime
    }
    Pet {
        int Id PK
        string OwnerId FK
        string Name
        string Species
        string Breed
        date BirthDate
        decimal WeightKg
        string PhotoPath
    }
    VaccinationRecord {
        int Id PK
        int PetId FK
        string VaccineName
        date AdministeredDate
        date NextDoseDate
        string Notes
    }
    Appointment {
        int Id PK
        int PetId FK
        int VeterinarianId FK
        int ServiceId FK
        datetime StartAt
        datetime EndAt
        int DurationMinutesSnapshot
        decimal PriceSnapshot
        int Status
        string ExaminationNote
    }

    ApplicationUser ||--o{ Pet : "sahiptir"
    ApplicationUser ||--o| Veterinarian : "hesabi"
    Clinic ||--o{ Service : "sunar"
    Clinic ||--o{ Veterinarian : "calistirir"
    Veterinarian ||--o{ VeterinarianService : "verir"
    Service ||--o{ VeterinarianService : "atanir"
    Veterinarian ||--o{ VeterinarianAvailability : "mesaisi"
    Pet ||--o{ VaccinationRecord : "asilari"
    Pet ||--o{ Appointment : "randevulari"
    Veterinarian ||--o{ Appointment : "bakar"
    Service ||--o{ Appointment : "hizmeti"
```

### Veri Bütünlüğü ve Algoritma Notları
- **Ücret ve Süre Snapshot’ı:** Randevu oluşturulduğu anda hizmetin `Price` ve `DurationMinutes` değerleri `Appointment` satırına kopyalanır; sonradan yapılan fiyat güncellemeleri geçmiş ciro raporlarını etkilemez.
- **Süre Bazlı Çakışma Kontrolü:** `AvailabilityService` ve `AppointmentService`, `[StartAt, EndAt)` yarı-açık aralığında `StartA < EndB && StartB < EndA` kuralıyla `Pending` ve `Approved` randevuları kontrol eder; `Rejected` veya `Cancelled` randevular saati tekrar boşa çıkarır.
- **IDOR ve Tarih Koruması:** Üyeler URL’den ID değiştirerek başka bir üyenin hayvanını veya aşı API’sini görüntüleyemez (`403 Forbidden`). Randevu aramasında geçmiş tarihler, ciro raporunda ise gelecek tarihler engellenir.

## 3. Ekran Görüntüleri

### Ana Sayfa ve Admin Paneli
![docs/screenshots/01-anasayfa.png](docs/screenshots/01-anasayfa.png)

![docs/screenshots/02-admin-panel.png](docs/screenshots/02-admin-panel.png)

### Evcil Hayvan Detayı, Aşı Karnesi ve Randevu Alma
![docs/screenshots/03-hayvan-asi.png](docs/screenshots/03-hayvan-asi.png)   

![docs/screenshots/04-randevu.png](docs/screenshots/04-randevu.png)

### REST API Destekli Klinik Bazlı Ciro Raporu
![docs/screenshots/05-rapor-api.png](docs/screenshots/05-rapor-api.png)

## 4. REST API Uçları ve Örnek İstek / Cevaplar

Tüm REST API uçları Entity yerine **DTO** döndürür, LINQ ile filtreleme/gruplama yapar ve uygun HTTP durum kodlarını (`200`, `201`, `400`, `401`, `403`, `404`, `409`) üretir. Admin panelindeki **Raporlar** sayfası verileri doğrudan `fetch('/api/reports/revenue-by-service')` ile bu API’den çeker.

| Metot | Uç | Açıklama | Yetki |
| :--- | :--- | :--- | :--- |
| `GET` | `/api/veterinarians?specialization=&serviceId=` | Veterinerleri uzmanlık veya hizmete göre LINQ ile filtreler | Açık |
| `GET` | `/api/availability?serviceId=1&date=2026-12-16` | Seçilen hizmet ve tarih için uygun hekim ve saatleri döner | Açık |
| `GET` | `/api/pets/{id}/vaccines` | Evcil hayvanın geçmiş ve yaklaşan aşılarını döner (IDOR korumalı) | Giriş Gerekli |
| `GET` | `/api/reports/revenue-by-service?clinicId=&from=&to=` | Klinik ve tarih aralığına göre hizmet bazlı randevu sayısı ve ciro raporu | Admin |
| `POST` | `/api/appointments` | Süre bazlı çakışma kontrollü yeni randevu oluşturur (`201` / `409`) | Üye |

### Örnek 1: `GET /api/pets/1/vaccines` (`200 OK`)
```json
{
  "petId": 1,
  "petName": "Maya",
  "species": "Köpek",
  "pastVaccines": [
    {
      "id": 1,
      "vaccineName": "Kuduz Aşısı",
      "administeredDate": "2026-12-14",
      "nextDoseDate": "2027-12-14",
      "notes": "Muayene #1: Genel durum iyi, aşı uygulandı."
    }
  ],
  "upcomingVaccines": [
    {
      "id": 1,
      "vaccineName": "Kuduz Aşısı",
      "administeredDate": "2026-12-14",
      "nextDoseDate": "2027-12-14",
      "notes": "Muayene #1: Genel durum iyi, aşı uygulandı."
    }
  ]
}
```

### Örnek 2: `GET /api/reports/revenue-by-service?clinicId=1` (`200 OK`)
```json
[
  {
    "serviceId": 1,
    "clinicName": "Sakarya Pati Veteriner Kliniği",
    "serviceName": "Genel Muayene",
    "totalAppointments": 2,
    "completedAppointments": 1,
    "totalRevenue": 1000.00
  }
]
```

## 5. Yapay Zekâ Entegrasyonu — MCP (Model Context Protocol)

Uygulama, `ModelContextProtocol.AspNetCore` paketiyle `/mcp` adresinde Streamable HTTP MCP sunucusu barındırır.

- **Yetkilendirme:** `/mcp` ucu özel `McpApiKey` şemasıyla korunur. Her üye **MCP Anahtarım** sayfasından kişisel anahtarını üretir; anahtar veritabanında yalnızca **SHA-256 özeti (`McpApiKeyHash`)** olarak saklanır. İstemciler `Authorization: Bearer <anahtar>` veya `X-Api-Key: <anahtar>` başlığıyla bağlanır.
- **Veri İzolasyonu ve Ortak Servisler:** Araçlar kimliği doğrudan doğrulanmış `ClaimTypes.NameIdentifier` üzerinden okur; kullanıcı yalnızca kendi evcil hayvanlarının verilerini sorgulayabilir ve MVC/REST API ile aynı iş kurallarını kullanır.

| MCP Aracı | Tür | Parametreler | Açıklama |
| :--- | :--- | :--- | :--- |
| `uygun_saatler` | Okuma | `hizmetId`, `tarih` (`yyyy-MM-dd`) | `IAvailabilityService` üzerinden boş hekim ve saatleri listeler |
| `asi_takvimi` | Okuma | `hayvanAdi` | `IVaccinationService` üzerinden anahtar sahibinin hayvanına ait geçmiş ve yaklaşan aşıları döner |
| `randevu_olustur` | **Yazma** | `hayvanAdi`, `hizmetId`, `hekimId`, `tarihSaat` | `IAppointmentService` üzerinden `Bekliyor` durumunda randevu oluşturur; çakışma varsa nedenini açıklar |

### MCP Inspector Test Ekran Görüntüsü
![docs/screenshots/06-mcp-asi-takvimi.png](.docs/screenshots/06-mcp-asi-takvimi.png)

![docs/screenshots/07-mcp-uygun-saatler.png](.docs/screenshots/07-mcp-uygun-saatler.png)

![docs/screenshots/08-mcp-randevu-olustur.png](.docs/screenshots/08-mcp-randevu-olustur.png)

## 6. Kurulum ve Çalıştırma
```bash
git clone https://github.com/farukkayra-18/VetClinic.Web.git
cd VetClinic.Web
dotnet restore
dotnet ef database update --project VetClinic.Web
dotnet run --project VetClinic.Web
```

- **Varsayılan Admin Hesabı:** `b241210039@sakarya.edu.tr` / `sau` *(Uygulama ilk açıldığında `SeedData` tarafından otomatik oluşturulur.)*
- **MCP Inspector ile Yerel Test:**
  ```bash
  npx @modelcontextprotocol/inspector
  ```
  Ardından `Streamable HTTP` ile `http://localhost:5013/mcp` adresine `X-Api-Key: vet_e8e137d3b1fa9899c8944d6cb5e5ec2c594cfe902c58b594` başlığıyla bağlanabilirsiniz.
