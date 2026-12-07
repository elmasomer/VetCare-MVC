# VetCare - Veteriner Kliniği Randevu ve Hasta Takip Sistemi

* **Öğrenci Numarası:** B241210048
* **Ad Soyad:** Ömer Hamza Elmas
* **Ders Grubu:** 1. Öğretim A Grubu
* **GitHub Deposu:** https://github.com/elmasomer/VetCare-MVC

## Proje Hakkında
VetCare, ASP.NET Core MVC (.NET 10 LTS) kullanılarak geliştirilen bir Veteriner Kliniği Randevu ve Hasta Takip Sistemidir. Uygulama; kliniklerin sunduğu hizmetleri, veteriner hekimlerin uzmanlık alanları ile müsaitlik saatlerini, evcil hayvanların muayene ve aşı geçmişini ve çakışma kontrollü randevu süreçlerini yönetmeyi hedefler.

Sistem ayrıca LINQ tabanlı raporlama uçları sunan bir **REST API** ve yapay zekâ asistanlarının doğrudan klinik verileriyle etkileşime geçebilmesini sağlayan bir **MCP (Model Context Protocol)** sunucusu içerecektir.

## Planlanan Teknolojiler
* ASP.NET Core MVC (.NET 10 LTS) & C#
* Entity Framework Core (Code First, Migration) & PostgreSQL
* ASP.NET Core Identity (Rol Bazlı Yetkilendirme: Admin, Veteriner, Üye)
* ModelContextProtocol.AspNetCore (MCP C# SDK)
* Bootstrap 5, HTML5, CSS3, JavaScript, jQuery

## Geliştirme Durumu
- [x] Proje iskeleti oluşturuldu ve GitHub deposu yapılandırıldı.
- [ ] Veritabanı modelleri ve EF Core Migration kurulumu
- [ ] ASP.NET Core Identity ve rol bazlı yetkilendirme
- [ ] Klinik, hizmet, veteriner, evcil hayvan ve aşı CRUD modülleri
- [ ] Çakışma kontrollü randevu ve onay mekanizması
- [ ] REST API (DTO + LINQ raporlama)
- [ ] MCP Sunucusu ve araçlar
- [ ] Arayüz düzenlemeleri, ER diyagramı ve ekran görüntüleri
