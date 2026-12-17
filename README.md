# VetCare - Veteriner Kliniği Randevu ve Hasta Takip Sistemi

- **Öğrenci No:** b241210048
- **Ad Soyad:** Ömer Hamza Elmas
- **Ders:** Web Programlama (Sakarya Üniversitesi Bilgisayar Mühendisliği)
- **Ders Grubu:** 1A
- **GitHub:** https://github.com/elmasomer/VetCare-MVC

## Proje Hakkında

VetCare; klinik bilgileri, hizmet tanımları, veteriner hekim çalışma saatleri, evcil hayvan/aşı kayıtları ve çakışmasız randevu yönetimini tek çatı altında toplayan ASP.NET Core MVC tabanlı bir web uygulamasıdır. Uygulama ayrıca dış istemciler için **REST API** ve **Model Context Protocol (MCP)** araçları sunar.

### Kullanılan Teknolojiler

- **Backend:** ASP.NET Core MVC (.NET 10), Entity Framework Core, ASP.NET Core Identity
- **Veritabanı:** PostgreSQL
- **Arayüz:** Razor Views, Bootstrap, jQuery Validation
- **API & Entegrasyon:** REST API (Bearer Token doğrulaması), Streamable HTTP MCP Server (`ModelContextProtocol`)

## Roller ve Yetkiler

- **Admin (`Yönetim Paneli`):** Klinik bilgilerini düzenler, hizmet CRUD ve hekim/uzmanlık CRUD işlemlerini yapar, hekim müsaitlik saatlerini yönetir, tüm randevuları salt okunur olarak takip eder ve hizmet bazlı randevu/gelir raporunu (LINQ) görüntüler.
- **Veteriner Hekim (`Hekim Randevuları`):** Yalnızca kendisine atanan randevuları görür, bekleyen randevuları onaylar veya reddeder, onaylı/tamamlanan işlemlere muayene notu girer ve kendisinden randevusu bulunan hastaların aşı ve muayene geçmişini (IDOR korumalı) inceler.
- **Üye (`Evcil Hayvanlarım` & `Randevularım`):** Kendi evcil hayvanlarını ve aşı kayıtlarını yönetir, hekim/hizmet/tarihe göre müsait saatleri getirerek çakışmasız randevu oluşturur, bekleyen veya onaylı randevularını iptal eder ve iptal/reddedilmiş kayıtları silebilir.

## Test Hesapları

- **Admin:** `b241210048@sakarya.edu.tr` / `sau`
- **Veteriner Hekim:** `dr.ayse@vetcare.com` / `sau`
- **Üye:** `uye@vetcare.com` / `sau`

## Veritabanı ER Diyagramı

```mermaid
erDiagram
    ApplicationUser {
        string Id PK
        string Email
        string FullName
    }
    Clinic {
        int Id PK
        string Name
        string Address
        string Phone
        timespan OpeningTime
        timespan ClosingTime
    }
    ClinicService {
        int Id PK
        int ClinicId FK
        string Name
        string Description
        int DurationMinutes
        decimal Price
    }
    Veterinarian {
        int Id PK
        int ClinicId FK
        string UserId FK
        string FullName
        string Specialization
        string Phone
    }
    VeterinarianService {
        int VeterinarianId PK,FK
        int ClinicServiceId PK,FK
    }
    VeterinarianAvailability {
        int Id PK
        int VeterinarianId FK
        int DayOfWeek
        timespan StartTime
        timespan EndTime
    }
    Pet {
        int Id PK
        string OwnerId FK
        string Name
        string Species
        string Breed
        date BirthDate
        decimal WeightKg
    }
    VaccinationRecord {
        int Id PK
        int PetId FK
        string VaccineName
        date AdministeredDate
        date NextDueDate
        string Notes
    }
    Appointment {
        int Id PK
        int PetId FK
        int VeterinarianId FK
        int ClinicServiceId FK
        datetime AppointmentDateTime
        decimal Price
        int Status
        string ExaminationNote
        datetime CreatedAt
    }

    Clinic ||--o{ ClinicService : offers
    Clinic ||--o{ Veterinarian : employs
    ApplicationUser ||--o| Veterinarian : linked_to
    ApplicationUser ||--o{ Pet : owns
    Veterinarian ||--o{ VeterinarianService : provides
    ClinicService ||--o{ VeterinarianService : assigned_to
    Veterinarian ||--o{ VeterinarianAvailability : works
    Pet ||--o{ VaccinationRecord : has
    Pet ||--o{ Appointment : booked_for
    Veterinarian ||--o{ Appointment : handles
    ClinicService ||--o{ Appointment : scheduled_as
```

## Kurulum ve Çalıştırma

`appsettings.json` dosyasında bağlantı bilgisi tutulmaz; yerel PostgreSQL bağlantısını `User Secrets` veya ortam değişkeni ile tanımlayın:

```bash
cd VetCare.Web
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=vetcare_db;Username=postgres;Password=YOUR_PASSWORD"
dotnet ef database update
dotnet run
```

Uygulama varsayılan olarak `http://localhost:5165` adresinde çalışır.

## REST API Uç Noktaları

| Yöntem | Uç Nokta | Yetki | Açıklama |
| --- | --- | --- | --- |
| `POST` | `/api/auth/token` | Açık | E-posta ve şifre ile Bearer Token üretir |
| `GET` | `/api/clinic/veterinarians` | Açık | Veteriner hekim listesini döndürür |
| `GET` | `/api/clinic/available-veterinarians` | Açık | Seçilen kriterlere göre uygun hekimleri listeler |
| `GET` | `/api/clinic/available-slots` | Açık | `serviceId` ve `date` için müsait saat aralıklarını döndürür |
| `GET` | `/api/clinic/revenue-report` | `Admin` | Hizmet bazlı randevu ve gelir raporunu döndürür |
| `GET` | `/api/clinic/pets/{petName}/vaccinations` | Giriş Yapmış | Kullanıcının evcil hayvanına ait aşı takvimini getirir |
| `POST` | `/api/clinic/appointments` | Giriş Yapmış | Yeni randevu oluşturur (ortak servis katmanı üzerinden) |

### Örnek İstek

```http
GET /api/clinic/available-slots?serviceId=1&date=2026-12-22 HTTP/1.1
Host: localhost:5165
```

```http
POST /api/clinic/appointments HTTP/1.1
Host: localhost:5165
Authorization: Bearer <TOKEN>
Content-Type: application/json

{
  "petId": 1,
  "veterinarianId": 1,
  "clinicServiceId": 1,
  "appointmentDateTime": "2026-12-22T09:00:00"
}
```

## MCP Sunucusu ve Araçlar

MCP uç noktası `Streamable HTTP` üzerinden `http://localhost:5165/mcp` adresinde yayınlanır ve `Authorization: Bearer <TOKEN>` başlığı ile doğrulanır.

| Araç Adı | Parametreler | Açıklama |
| --- | --- | --- |
| `uygun_saatler` | `serviceId`, `date` (`yyyy-MM-dd`) | Belirtilen hizmet ve tarih için müsait hekim saatlerini listeler |
| `asi_takvimi` | `petName` | Giriş yapan kullanıcının evcil hayvanına ait aşı takvimini getirir |
| `randevu_olustur` | `petId`, `veterinarianId`, `clinicServiceId`, `appointmentDateTime` | Evcil hayvan için seçilen hekim, hizmet ve saatte randevu oluşturur |

### MCP Inspector Çıktısı (`uygun_saatler`)

![MCP Inspector - uygun_saatler](docs/screenshots/mcp-uygun-saatler.png)

`uygun_saatler` aracı `serviceId: 1` ve `date: 2026-12-22` parametreleriyle çalıştırıldığında dönen örnek çıktı:

```json
[
  {
    "VeterinarianId": 1,
    "VeterinarianName": "Dr. Ayşe Yılmaz",
    "StartTime": "2026-12-22T09:00:00Z",
    "EndTime": "2026-12-22T09:30:00Z"
  }
]
```