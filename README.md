# Helal Rehber — Helal mi?

Paketli gıda etiketlerini ve restoran menülerini **helal hassasiyeti, E-kod katkıları ve kişisel alerjenler** açısından analiz etmeye yardımcı olan çok platformlu (Web + Android Mobil) bir **C# / .NET 10** dönem projesidir.

- **Web & REST API (`BlazorApp1`):** C# / ASP.NET Core Blazor (Interactive Server) + Minimal REST API
- **Android Mobil (`helalharam`):** C# / .NET MAUI (Android) — Samsung Galaxy Tab S9 FE üzerinde canlı test edilmiştir
- **Veritabanı:** **Microsoft SQL Server Express (`.\SQLEXPRESS` → `HelalRehberDb`)** + **Entity Framework Core 10** *(taşınabilir test ortamları için otomatik SQLite yedeği korunur)*
- **Ortak Katman (`Shared/`):** Web ve Mobil projeleri aynı E-kod, alerjen, favori, doğrulama ve 3 dil (`TR / EN / AR`) kurallarını paylaşır.

---

## Temel Özellikler

- **Gerçek Barkod Sorgulama (Open Food Facts API v3.6):** Barkodla marka, ürün fotoğrafı, özgün içindekiler, alerjenler, sertifika durumu ve kaynak bağlantısı gösterimi (`IMemoryCache` + hız sınırı korumalı).
- **Kamera Barkod Tarama & Otofokuslu Fotoğraftan Barkod Çözme:** Android cihazda `ZXing.Net.Maui` canlı tarama + net fotoğraf çekip `ZXing Bitmap` / `ML Kit OCR` + GS1 kontrol rakamı doğrulamalı barkod okuma.
- **Etiket & Menü OCR + Satır Satır Helal / Haram Analizi:** Google ML Kit (Latin, Çince, Japonca, Korece, Devanagari) ile fotoğraf okuma; menülerde domuz/alkol/E120 içeren yemekleri **kırmızı (`⛔ HARAM / KISITLI`)**, et/jelatin/sos içerenleri **sarı (`⚠ ŞÜPHELİ · SOR`)**, riskli ifade rastlanmayanları **yeşil** kartlarla ayırma.
- **14 Kurallı İçerik Motoru & Çevrimdışı E-Kod Sözlüğü (`/ecodes`):** `E120`, `E441`, `E471`, `E472`, `E422`, `E476`, `E481`, `E542`, `E627/631/635`, `E904`, `E920/921`, `E1510` dahil 24 katkı maddesi rehberi, olumsuzlama (`pork-free`, `domuz içermez`) koruması ve DHCE/IFANCA kaynak bağlantıları.
- **Kişisel Alerjen & Diyet Profili (`/food-preferences`):** 14 alerjen grubu, glüten, laktoz, vejetaryen/vegan ve özel kaçınılan içerikler; barkod, ürün detayı, OCR ve menü ekranlarında otomatik uyarı kartları.
- **10 Dilde Sesli Restoran Soru Kartları (`/questions`):** Türkçe, İngilizce, Arapça, Fransızca, Almanca, İtalyanca, İspanyolca, Japonca, Korece ve Çince sabit sorular; Web'de `SpeechSynthesis`, Android'de Samsung + Google TTS otomatik yedekli seslendirme.
- **Harita ve Seyahat (`/travel`):** OpenStreetMap / Overpass API ve Leaflet ile seçili şehirde `diet:halal` etiketli mekan araması.
- **Favoriler, Topluluk Oylaması & Yönetici İncelemesi:** Güvenli/Şüpheli kişisel favori listeleri, topluluk faydalı oy `%` oran çubuğu ve rozet kartları, düzeltme önerileri, geri bildirim, sertifika belge inceleme ve rol korumalı `/admin` paneli.
- **3 Arayüz Dili:** Türkçe, English ve العربية (sağdan sola RTL destekli).

---

## Nesne Tabanlı Programlama (OOP) & Mimari Özeti

| OOP İlkesi | Projedeki Örnekler |
|---|---|
| **Sınıf & Nesne / DTO** | `BlazorApp1/Models/Product.cs`, `Restaurant.cs`, `CorrectionSubmission.cs`, `CommunityPost.cs` ve değişmez `record` DTO'lar (`OffProduct`, `IngredientAssessment`, `ECodeEntry`, `MenuLineFinding`) |
| **Kapsülleme (Encapsulation)** | `OpenFoodFactsCatalog` (`private readonly SemaphoreSlim gate`, `Queue<DateTimeOffset> requests`), `TravelCatalog`, `helalharam/ApiConfig.cs` |
| **Kalıtım (Inheritance)** | `AppDbContext : DbContext`, `OffProductPage : ContentPage`, `ProductDetailsPage : ContentPage`, `BarcodeScannerPage : ContentPage`, `QuestionCardsPage : ContentPage`, `TtsUtteranceListener : UtteranceProgressListener` |
| **Çok Biçimlilik (Polymorphism / Override)** | `override OnModelCreating`, `override OnAppearing` / `OnDisappearing`, `override OnDone` / `OnError` / `OnStop` |
| **Özel Arayüz (Interface) & Bağımlılık Enjeksiyonu (DI)** | Kendi tanımladığımız **`IProductCatalog`** (`ProductCatalog : IProductCatalog`) ve **`IRestaurantCatalog`** (`RestaurantCatalog : IRestaurantCatalog`) + .NET/Android arayüzleri (`IDbContextFactory<AppDbContext>`, `IHttpClientFactory`, `IMemoryCache`, `IAntiforgery`, `AndroidTts.IOnInitListener`) |

---

## Proje Yapısı

| Klasör | İçerik |
|---|---|
| `BlazorApp1/` | ASP.NET Core Blazor Web arayüzü, Minimal REST API ve EF Core + SQL Server (`AppDbContext` — 12 tablo) |
| `helalharam/` | .NET MAUI Android mobil istemcisi (5 sekme: Katalog · Favoriler · Menü · Deneyimler · Profil) |
| `Shared/` | Web ve Mobil arasında paylaşılan modeller, E-kod sözlüğü, alerjen/favori kuralları ve TR/EN/AR metin kataloğu |
| `tools/` | Yerel yönetici/çeviri kurulum araçları ve isteğe bağlı Python OPUS-MT çeviri servisi |
| `tests/` | C#, Python, JavaScript ve Android doğrulama projeleri |
| `docs/` | Savunma rehberi, sunum kontrol listesi, kurulum ve ölçüm dokümanları |

---

## Kurulum ve Çalıştırma

### Gereksinimler
- **.NET 10 SDK** (MAUI Android iş yükü ile)
- **Visual Studio 2022 / 2026**
- **Microsoft SQL Server Express (`.\SQLEXPRESS`)** + **SSMS** *(SQL Server bağlantısı kaldırılırsa otomatik SQLite çalışır)*

### 1. Web + REST API + SQL Server Başlatma
1. `helalharam.slnx` çözümünü Visual Studio'da açın, başlangıç projesi olarak **`BlazorApp1`** seçip **`Ctrl + F5`** ile çalıştırın *(veya terminalden)*:
   ```powershell
   dotnet run --project BlazorApp1/BlazorApp1.csproj --launch-profile http
   ```
2. Tarayıcıda **`http://localhost:5088`** adresini açın.
3. İlk çalıştırmada Entity Framework Core, `.\SQLEXPRESS` üzerinde **`HelalRehberDb`** veritabanını ve **12 ilişkisel tabloyu** (`Products`, `ProductMetadata`, `Restaurants`, `RestaurantMetadata`, `CorrectionSubmissions`, `CorrectionReviews`, `FeedbackSubmissions`, `CertificateEvidence`, `CertificateEvidenceReviews`, `CommunityPosts`, `CommunityVotes`, `CommunityDecisions`) otomatik oluşturur. SSMS'ten `localhost\SQLEXPRESS` (Windows Authentication) ile bağlanıp tabloları canlı inceleyebilirsiniz.

### 2. Android Tablet / Emülatör Bağlantısı
- **Fiziksel Android Tablet (USB):** Tableti USB hata ayıklama açık bağlayın ve köprüyü açın:
  ```powershell
  & "$env:LOCALAPPDATA\Android\Sdk\platform-tools\adb.exe" reverse tcp:5088 tcp:5088
  ```
  `ApiConfig.cs` fiziksel cihazı otomatik algılayıp `http://127.0.0.1:5088/` adresine bağlanır.
- **Android Emülatör:** Otomatik olarak `http://10.0.2.2:5088/` adresini kullanır.

### 3. İsteğe Bağlı Servisler
- **Yönetici Paneli (`/admin`):** Varsayılan parola içermez; kurulum için [docs/YONETIM_INCELEME.md](docs/YONETIM_INCELEME.md).
- **Yerel OPUS-MT Çeviri (`http://127.0.0.1:5002`):** Kurulum için [docs/OPUS_ENTEGRASYON.md](docs/OPUS_ENTEGRASYON.md).

---

## Kapsam ve Doğruluk Sınırları

Uygulama **helal sertifikası, kesin dini hüküm (fetva) veya alerjen yokluğu garantisi vermez**. Etiket/menü metinlerindeki riskli ifadeleri kaynaklarıyla (DHCE, IFANCA, EFSA) gösterir; yerel başlangıç kayıtları açıkça **DEMO** olarak işaretlidir.

---

## Dokümantasyon

- [Hoca Kod Savunma Rehberi](docs/HOCA_SAVUNMA_REHBERI.md)
- [Sunum Kontrol Listesi](docs/SUNUM_KONTROL_LISTESI.md)
- [Android Test Sürümü](docs/ANDROID_TEST.md) · [Web Yayın Hazırlığı](docs/WEB_YAYIN.md)
- [Gizlilik ve Kullanım Sınırları](docs/HATA_GIZLILIK.md) · [Güvenlik Politikası](SECURITY.md) · [Üçüncü Taraf Lisansları](THIRD_PARTY_NOTICES.md)

Copyright © 2026 Feyza Elibüyük.
