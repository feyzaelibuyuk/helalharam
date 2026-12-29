# Helal Rehber — Proje Sunumu & Hoca Kod Savunma Rehberi (30 Aralık)

Bu rehber, sunum sırasında hocanın **"Kodları aç, şunu nasıl yaptın?"** diye sorabileceği her başlık için **hangi dosyayı açacağını** ve **kısa, net ne söyleyeceğini** tek yerde toplar.

---

## 1. 30 Saniyelik Proje Özeti ("Projeni kısaca anlat")

> *"Helal Rehber, tüketicilerin hem paketli gıdalarda hem de restoran menülerinde içerik ve alerjen risklerini hızlıca kontrol edebilmesi için geliştirdiğim **çok platformlu (Web + Android Mobil)** bir sistemdir. Arka tarafta **ASP.NET Core Blazor & REST API** ve **SQL Server (Entity Framework Core)** kullanıyor; ön tarafta hem **Web uygulaması** hem de **Android (.NET MAUI)** mobil uygulama aynı API ve veritabanına bağlanıyor. Gerçek barkodlar için **Open Food Facts API**, harita için **OpenStreetMap Overpass API**, etiket/menü okuma için **Google ML Kit OCR** ve restoran soru kartları için **10 dilde Android seslendirme (TTS)** entegre ettim. Sistem kesin fetva veya sertifika vermez; etiket ve kaynak verisine dayalı şeffaf ön değerlendirme sunar."*

---

## 2. Kullandığım Teknolojiler (Hızlı Tablo)

| Katman | Teknoloji / Kütüphane | Projede Ne İşe Yarıyor? |
|---|---|---|
| **Dil & Platform** | C# / .NET 10 | Tüm Backend, Web, Mobil ve Ortak (Shared) katmanlar |
| **Web & REST API** | ASP.NET Core Blazor (Interactive Server) + Minimal API | Web arayüzü (`http://localhost:5088`) + mobilin kullandığı `/api/...` uç noktaları |
| **Mobil Uygulama** | .NET MAUI (Android) | Samsung Galaxy Tab S9 FE üzerinde çalışan yerel Android uygulaması |
| **Veritabanı & ORM** | **Microsoft SQL Server Express (`.\SQLEXPRESS`)** + **Entity Framework Core 10** *(yedek: SQLite)* | 12 ilişkisel tablo, PK/FK, indeksler, eşzamanlılık kontrolü (`HelalRehberDb`) |
| **Ortak Kod Katmanı** | `Shared/` (C# ortak dosyaları) | Web ve Mobil'in aynı E-kod, alerjen, favori, doğrulama ve 3 dil (`TR/EN/AR`) kurallarını paylaşması (DRY prensibi) |
| **Dış API #1** | Open Food Facts REST API v3.6 | Dünya genelinden gerçek barkod ve içindekiler verisi çekme |
| **Dış API #2** | OpenStreetMap / Overpass API | Seçilen şehir/konumda `diet:halal` etiketli restoranları haritada bulma |
| **Yerel Çeviri API** | Python OPUS-MT (`http://127.0.0.1:5002`) | Yabancı dildeki etiket ve menü metinlerini çevirme |
| **Barkod & OCR** | ZXing.Net.Maui + Google ML Kit OCR (Latin/Çince/Japonca/Korece/Devanagari) | Kamera ile canlı/fotoğraflı barkod okuma ve etiket/menü yazısını metne çevirme |
| **Seslendirme** | Android `TextToSpeech` (Samsung + Google TTS otomatik yedekli) | Restoran soru kartlarını 10 dilde sesli okuma |
| **Güvenlik** | Cookie Authentication, Role Authorization (`Admin`), Antiforgery (CSRF), Rate Limiting | Admin girişi koruması, form güvenliği ve spam/DoS engelleme |

---

## 3. Veritabanı (SQL Server / SSMS) — Hocaya Canlı Gösterim

### SSMS Bağlantı Bilgileri
- **Server name:** `.\SQLEXPRESS` *(veya `DESKTOP-IG59NHL\SQLEXPRESS`)*
- **Authentication:** `Windows Authentication`
- **Database adı:** `HelalRehberDb`
- **Bağlantı cümlesinin bulunduğu dosya:** `BlazorApp1/appsettings.Development.json`
- **Bağlantıyı kuran kod:** `BlazorApp1/Program.cs` → `options.UseSqlServer(sqlServerConnection)`
- **12 tablo ve ilişkilerin tanımlandığı dosya:** `BlazorApp1/Data/AppDbContext.cs`

### Veritabanındaki 12 Tablo ve İlişkileri
1. `Products` ↔ `ProductMetadata` *(1'e 1 ilişki, `ProductId` Foreign Key, Cascade Delete)*
2. `Restaurants` ↔ `RestaurantMetadata` *(1'e 1 ilişki, `RestaurantId` Foreign Key, Cascade Delete)*
3. `CorrectionSubmissions` ↔ `CorrectionReviews` *(1'e Çok ilişki, `SubmissionId` Foreign Key, Unique Index `(SubmissionId, Revision)`, Concurrency Token)*
4. `FeedbackSubmissions` *(Kullanıcı geri bildirimleri)*
5. `CertificateEvidence` ↔ `CertificateEvidenceReviews` *(1'e Çok ilişki, sertifika belge inceleme akışı)*
6. `CommunityPosts` ↔ `CommunityVotes` ve `CommunityDecisions` *(1'e Çok ilişkiler, bileşik anahtar `PRIMARY KEY (PostId, OwnerKey)` ile aynı kişinin aynı gönderiye çift oy vermesi veritabanı seviyesinde engellenir!)*

### Hoca "Sistemden bir şey değiştir, SSMS'te değiştiğini göster" Derse:
SSMS'te **`HelalRehberDb`** seçiliyken **New Query** aç ve şu sorguları hazır tut:

```sql
-- 1. Kayıtlı ürünler ve restoranlar
SELECT * FROM dbo.Products;
SELECT * FROM dbo.Restaurants;

-- 2. Canlı eklenen düzeltme önerileri (Web veya Mobilden gönder → F5 ile anında gör!)
SELECT TOP 10 Id, Kind, TargetName, Field, Suggestion, Status, CreatedUtc
FROM dbo.CorrectionSubmissions
ORDER BY CreatedUtc DESC;

-- 3. Canlı eklenen geri bildirimler
SELECT TOP 10 Id, Category, Message, Client, CreatedUtc
FROM dbo.FeedbackSubmissions
ORDER BY CreatedUtc DESC;

-- 4. Canlı topluluk paylaşımları ve oylamaları
SELECT TOP 10 Id, Status, Revision, CreatedUtc, Payload
FROM dbo.CommunityPosts
ORDER BY CreatedUtc DESC;

SELECT * FROM dbo.CommunityVotes;
```

**Canlı Demo Akışı (30 saniye):**
1. Web (`http://localhost:5088`) veya Tablet uygulamasında herhangi bir ürünü aç → **"Bilgi Düzelt veya Eksik Bildir"** butonuna bas → örnek bir düzeltme önerisi gönder.
2. SSMS ekranına geç → `SELECT TOP 10 ... FROM dbo.CorrectionSubmissions ORDER BY CreatedUtc DESC;` sorgusunu **Execute (F5)** yap → **Az önce girdiğin satırın anında SQL Server'a yazıldığını göster!**
3. *(Bonus — Güncelleme / UPDATE testi:)* Web'de `/admin` sayfasından o öneriyi inceleyip durumunu `accepted` veya `needs_info` yap → SSMS'te tekrar **F5** yap → hem `CorrectionSubmissions.Status` kolonunun güncellendiğini hem de `CorrectionReviews` tablosuna yeni denetim kaydı eklendiğini göster!

---

## 4. API Bağlantıları Nerede? ("API'yi nereye bağladın, kodu göster")

| Ne İçin? | Açacağın Dosya | Göstereceğin Yer |
|---|---|---|
| **Kendi REST API uç noktalarımız** | `BlazorApp1/Program.cs` | `app.MapGet("/api/products", ...)`, `app.MapGet("/api/off/products/{barcode}", ...)`, `app.MapPost("/api/corrections", ...)`, `app.MapGet("/api/ecodes", ...)` |
| **Mobilin Backend API'ye bağlandığı merkez** | `helalharam/ApiConfig.cs` | `BaseUrl` (Fiziksel tablette `127.0.0.1:5088`, Emülatörde `10.0.2.2:5088`) ve `CreateClient()` |
| **Mobilden API çağırma örneği** | `helalharam/OffProductPage.cs` | `await client.GetAsync($"api/off/products/{Uri.EscapeDataString(barcode)}")` ve `ReadFromJsonAsync<Result>()` |
| **Dış API #1: Open Food Facts** | `BlazorApp1/Program.cs` + `BlazorApp1/Services/OpenFoodFactsCatalog.cs` | `AddHttpClient("OpenFoodFacts", ...)` ve `client.GetAsync($"api/v3.6/product/{code}.json?fields={fields}")` |
| **Dış API #2: OpenStreetMap / Overpass** | `BlazorApp1/Program.cs` + `BlazorApp1/Services/TravelCatalog.cs` | `AddHttpClient("Overpass", ...)` ve `clients.CreateClient("Overpass").SendAsync(...)` |
| **Yerel API #3: Python OPUS Çeviri** | `BlazorApp1/Program.cs` + `BlazorApp1/Services/TranslationService.cs` | `AddHttpClient("Translator", ...)` (`http://127.0.0.1:5002/`) |

---

## 5. Nesne Tabanlı Programlama (OOP) Nerede Kullanıldı?

Hoca **"OOP prensiplerini projenin neresinde kullandın?"** diye sorduğunda şu 5 örneği doğrudan kodda açıp gösterebilirsin:

1. **Sınıf, Nesne ve Veri Modelleri (Class / Object / Record DTO):**
   - `BlazorApp1/Models/Product.cs` (`Product` entity sınıfı — `Products` tablosunu temsil eder)
   - `BlazorApp1/Services/IngredientEvaluator.cs` (`IngredientFinding`, `IngredientAssessment` değişmez `record` DTO sınıfları)
   - `Shared/ECodeCatalog.cs` (`ECodeEntry` kaydı)

2. **Kapsülleme (Encapsulation):**
   - `BlazorApp1/Services/OpenFoodFactsCatalog.cs`: `private readonly SemaphoreSlim gate` ve `private readonly Queue<DateTimeOffset> requests` alanları dışarıdan gizlidir; hız sınırı ve önbellek sadece `FindAsync(...)` metodu üzerinden kontrollü çalışır.
   - `helalharam/ApiConfig.cs`: Bağlantı modu `Preferences` anahtarı `private const string ModeKey` olarak gizlenir, dışarıya güvenli `Mode` property'si ile açılır (geçersiz değer girilmesi engellenir).

3. **Kalıtım (Inheritance):**
   - `BlazorApp1/Data/AppDbContext.cs`: `public sealed class AppDbContext : DbContext` (EF Core taban sınıfından miras alır).
   - `helalharam/OffProductPage.cs`, `ProductDetailsPage.cs`, `BarcodeScannerPage.cs`, `QuestionCardsPage.cs`: Tümü MAUI'nin `ContentPage` sınıfından miras alır.
   - `helalharam/QuestionCardsPage.cs`: `TtsUtteranceListener : UtteranceProgressListener` (Android yerel ses dinleyicisinden miras alır).

4. **Polimorfizm / Metot Ezme (Polymorphism / Override):**
   - `BlazorApp1/Data/AppDbContext.cs`: `protected override void OnModelCreating(ModelBuilder modelBuilder)` — EF Core'un şema oluşturma davranışını kendi tablo/FK kurallarımıza göre özelleştiriyoruz.
   - `helalharam/OffProductPage.cs` ve `QuestionCardsPage.cs`: `protected override async void OnAppearing()` / `protected override void OnDisappearing()` — sayfa açılıp kapanırken otomatik veri yükleme ve ses motorunu kapatma davranışı.
   - `helalharam/QuestionCardsPage.cs`: `override void OnDone`, `OnError`, `OnStop`.

5. **Soyutlama, Özel Arayüzler (Custom Interfaces) ve Bağımlılık Enjeksiyonu (DI):**
   - **Kendi tanımladığımız arayüzler:** `BlazorApp1/Services/ProductCatalog.cs` içinde **`IProductCatalog`** (`ProductCatalog : IProductCatalog`) ve `BlazorApp1/Services/RestaurantCatalog.cs` içinde **`IRestaurantCatalog`** (`RestaurantCatalog : IRestaurantCatalog`).
   - `BlazorApp1/Program.cs`: `AddScoped<IProductCatalog>(...)` ve `AddScoped<IRestaurantCatalog>(...)` ile DI konteynerine kaydedilir; hem REST API uç noktaları hem de `Home.razor` (`@inject IProductCatalog Catalog`) ve `ProductDetails.razor` somut sınıf yerine bu arayüzlere bağımlıdır!
   - Ayrıca hazır .NET/Android arayüzleri: **`IDbContextFactory<AppDbContext>`**, **`IHttpClientFactory`**, **`IMemoryCache`**, **`IAntiforgery`** ve `helalharam/QuestionCardsPage.cs` içinde `TtsInitListener : AndroidTts.IOnInitListener`.
   - Bu sayede veritabanı (SQLite ↔ SQL Server) değiştiğinde servis ve sayfa kodları değişmeden çalışır!

---

## 6. Hocanın Sorabileceği Sık Sorular & Kısa Cevaplar

- **"Hem Web hem Mobil aynı veriyi mi kullanıyor?"**
  > *"Evet. `BlazorApp1` hem Web arayüzünü hem REST API'yi sunar; Android MAUI uygulaması da aynı `/api/...` uç noktalarına bağlanarak aynı SQL Server veritabanıyla (`HelalRehberDb`) konuşur. Ayrıca `Shared` klasöründeki E-kod, alerjen ve 3 dil (`TR/EN/AR`) kuralları iki projede birebir ortaktır."*

- **"Bir ürünün barkodu veritabanında yoksa ne oluyor?"**
  > *"Önce kendi yerel kataloğumuza bakıyor, yoksa Open Food Facts API'ye soruyor. Orada da yoksa veya içindekiler boşsa kullanıcıyı doğrudan **Etiket Fotoğrafı / OCR** ekranına yönlendiriyor; Google ML Kit ile ambalaj yazısını okuyup aynı 14 kurallı analizden ve kişisel alerjen kontrolünden geçiriyor."*

- **"Uygulama bir ürüne kesin 'Helal' veya 'Haram' diyor mu?"**
  > *"Hayır, etik ve hukuki olarak bu özellikle sınırlandırıldı. Uygulama fetva veya resmi sertifika yerine geçmez; etikette geçen domuz türevi veya E120 gibi maddeleri kısıtlı, E471/jelatin/aroma gibi kaynağı belirsiz maddeleri şüpheli/kontrol gerekir diye kaynak bağlantısıyla (DHCE/IFANCA) gösterir. İlk açılışta da sorumluluk reddi ekranı çıkar."*

- **"Güvenlik için neler yaptın?"**
  > *"Admin paneli için HttpOnly + SameSite=Strict Cookie tabanlı kimlik doğrulama ve rol yetkilendirmesi (`[Authorize(Policy="Admin")]`), tüm POST formlarında CSRF/Antiforgery doğrulaması, API ve formlarda IP bazlı Rate Limiting (hız sınırı), dosya yüklemelerinde sihirli bayt (MIME) kontrolü ve eşzamanlı düzenleme çakışmaları için `ConcurrencyToken` kullandım."*

- **"İçindekilerde 'domuz içermez' veya 'alkol yok' yazarsa yanlışlıkla haram mı diyor?"**
  > *"Hayır. `IngredientEvaluator.cs` içindeki Regex motoru eşleşmenin önündeki ve sonrasındaki kelimelere bakar (`no`, `without`, `içermez`, `yok`, `free`, `eser miktarda`). Olumsuzlama varsa bunu yasaklı madde değil, 'içermez beyanı' olarak ayırır."*

---

## 7. Çarşamba Sunumu Başlatma Sırası (3 Adım)

1. **Backend + Web + SQL Server'ı başlat (PowerShell):**
   ```powershell
   dotnet run --project "c:\Users\Feyza Elibüyük\source\repos\helalharam\BlazorApp1\BlazorApp1.csproj" --launch-profile http
   ```
   Tarayıcıda **`http://localhost:5088`** aç.
2. **SSMS'i aç:** `.\SQLEXPRESS` (Windows Authentication) → `Databases → HelalRehberDb → Tables`.
3. **Tableti USB ile bağla ve köprüyü aç (PowerShell):**
   ```powershell
   & "$env:LOCALAPPDATA\Android\Sdk\platform-tools\adb.exe" reverse tcp:5088 tcp:5088
   ```
   *(Varsa `scrcpy` ile tablet ekranını da projeksiyona yansıt.)*
