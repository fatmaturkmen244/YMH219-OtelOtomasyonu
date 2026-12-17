# 🏨 YMH219 — Otel Otomasyonu ve Rezervasyon Sistemi

> **Nesne Tabanlı Programlama (YMH 219)** Dönem Sonu Projesi kapsamında C#, **DevExpress WinForms**, **Entity Framework Core (SQLite)** ve **ML.NET** kullanılarak geliştirilmiş katmanlı masaüstü otel yönetim sistemi.

---

## 📌 Proje Özeti ve Amacı

**YMH219-OtelOtomasyonu**, otel odalarının, müşteri kayıtlarının, çakışma kontrollü rezervasyonların, Check-In / Check-Out süreçlerinin ve tahsilat işlemlerinin tek bir merkezden yönetilmesini sağlayan masaüstü uygulamasıdır.

Proje, **DevExpress** arayüz bileşenlerini, **Entity Framework Core + SQLite** ilişkisel veritabanı mimarisini, **ML.NET** tabanlı yapay zeka oda öneri sistemini ve dönem boyunca öğrenilen tüm **Nesne Tabanlı Programlama (OOP)** ilkelerini bir araya getirir.

---

## 🛠️ Kullanılan Teknoloji ve NuGet Paketleri

| Katman | Teknoloji / Paket |
| :--- | :--- |
| **Dil & Çatkı** | C# 12 · .NET (`net10.0-windows` / Windows Forms) |
| **Arayüz (UI)** | `DevExpress.Win.Grid` (`26.2.3`) — `XtraForm`, `XtraTabControl`, `GridControl`, `GridView`, `SimpleButton`, `TextEdit`, `SpinEdit`, `DateEdit`, `ComboBoxEdit`, `MemoEdit` |
| **Veritabanı & ORM** | `Microsoft.EntityFrameworkCore.Sqlite` (`9.0.0`) — SQLite ilişkisel veritabanı |
| **Yapay Zeka (AI)** | `Microsoft.ML` (`4.0.0`) — `SdcaMaximumEntropy` çok sınıflı oda öneri modeli |

---

## 🧱 Mimari ve OOP Tasarımı

- **Kalıtım & Soyutlama:** `abstract class Kisi` → `Musteri` ve `Personel`; `abstract class OdaFiyatStratejisi` → `StandartFiyatStratejisi`, `DeluxeFiyatStratejisi`, `SuitFiyatStratejisi`, `KralDairesiFiyatStratejisi`.
- **Çok Biçimlilik:** `BilgiOzeti()`, `RolAdi` ve `OdaFiyatStratejisi.Hesapla(...)`.
- **Kapsülleme & Doğrulama:** `TcKimlikNo` (11 hane), `GecelikTabanFiyat > 0`, `Tutar > 0`, `CikisTarihi > GirisTarihi`.
- **Generic Yapılar & Arayüz:** `IRepository<T>` ve `EfRepository<T> where T : class`, `Dictionary<OdaDurumu, int>`.
- **Özel İstisna Yönetimi:** Çakışan tarih aralıklarında `RezervasyonCakismaHatasi` fırlatılır ve `try/catch` ile yakalanır.

---

## 🚀 Kurulum ve Çalıştırma Adımları

1. **Depoyu klonlayın:**
   ```bash
   git clone https://github.com/fatmaturkmen244/YMH219-OtelOtomasyonu.git
   cd YMH219-OtelOtomasyonu
   ```
2. **NuGet paketlerini geri yükleyin ve çalıştırın:**
   ```bash
   dotnet restore
   dotnet run --project OtelOtomasyonu/OtelOtomasyonu.csproj
   ```
   *(Alternatif olarak `YMH219-OtelOtomasyonu.sln` dosyasını Visual Studio'da açıp `F5` ile çalıştırabilirsiniz.)*

---

## 📸 Arayüz Sekmeleri ve Ekran Görüntüleri

Uygulama 4 ana DevExpress sekmesinden oluşmaktadır:
1. **Odalar Yönetimi (`DevExpress GridControl` ve Üst KPI Kartları):** Oda listesi, doluluk/durum özet kartları ve ekleme/güncelleme/silme paneli.
2. **Müşteri Yönetimi:** TC Kimlik doğrulamalı müşteri ve personel kayıtları.
3. **Rezervasyon, Check-In/Out ve Ödeme İşlemleri:** Tarih çakışma kontrollü rezervasyon oluşturma, giriş/çıkış ve tahsilat yönetimi.
4. **Yapay Zeka (ML.NET) Akıllı Oda Öneri Asistanı:** Kişi sayısı, gece sayısı, hafta sonu, VIP ve bütçe parametrelerine göre oda tipi ve uygun oda önerisi.

> Ekran görüntülerini otomatik almak için uygulamayı çalıştırıp DevExpress değerlendirme penceresini onayladıktan sonra `--screenshots screenshots` parametresini kullanabilirsiniz.

---

## 👤 Öğrenci Bilgileri

- **Adı Soyadı:** Fatma Türkmen
- **Öğrenci Numarası:** `250541063`
- **Ders:** YMH 219 — Nesne Tabanlı Programlama (Dönem Sonu Projesi)
