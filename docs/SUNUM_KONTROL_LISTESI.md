# 30 Aralık Sunumu — Kısa Kontrol Listesi ve Prova Rehberi

## 1. Sunum Öncesi Açılış (5 Dakika Önce)

1. **GitHub Desktop:** `main` branch'inin seçili ve `Changes` alanının temiz olduğunu kontrol edin.
2. **Web / API Sunucusu:** Depo kökünde başlatın ve açık bırakın:
   ```text
   dotnet run --project BlazorApp1/BlazorApp1.csproj --launch-profile http
   ```
   Tarayıcıda `http://localhost:5088` açıldığını ve logonun/kataloğun geldiğini doğrulayın.
3. **Yerel Çeviri Motoru (İsteğe bağlı):** Çeviri gösterecekseniz `start-opus-translation.cmd` dosyasını açıp arka planda açık bırakın (EN→TR OPUS modeli kurulu olmalı).
4. **Mobil Gösterim — Seçenek A: Gerçek Android Tablet ile Canlı Kamera + Projeksiyon (Önerilen)**
   - Tablette *Geliştirici Seçenekleri → USB Hata Ayıklama* açık olsun; tableti USB kablosuyla bilgisayara bağlayın.
   - Güncel paketi kurun: `artifacts/android-test/HelalRehber-0.1.0-test.apk` (`adb install -r ...`).
   - USB API köprüsünü açın (okul Wi-Fi'ına bağlı kalmadan doğrudan kablo üzerinden çalışır):
     ```text
     adb reverse tcp:5088 tcp:5088
     ```
   - Tablette **Helal Rehber → Profil → Bağlantıyı kontrol et** ekranından **`USB Tablet / Cihaz (127.0.0.1)`** seçeneğine dokunup **`Bağlantıyı kontrol et`** ile yeşil onayı görün.
   - Bilgisayarda **scrcpy** açarak tablet ekranını projeksiyona yansıtın — artık gerçek ürün barkodlarını ve etiket/menü fotoğraflarını tablet kamerasıyla canlı okutabilirsiniz!
5. **Mobil Gösterim — Seçenek B: Android Emülatör (B Planı)**
   - Visual Studio'da `helalharam` projesini ve `Pixel_7` / API 35 emülatörünü seçip çalıştırın (`10.0.2.2:5088` varsayılandır).
   - Emülatör galerisine önceden 2–3 gerçek ürün etiketi ve restoran menüsü fotoğrafı koyun; canlı OCR'ı *Galeriden Seç* ile gösterebilirsiniz.

---

## 2. Önerilen 8–10 Dakikalık Sunum Akışı

1. **İlk Açılış & Marka Kimliği (30 sn):**
   - Yeni **Helal Rehber** logosu ve **İlk Açılış Sorumluluk Reddi** ekranını gösterin *(önceden onaylandıysa Profil → İlk açılış bilgilendirmesini göster ile tekrar açabilirsiniz)*.
   - Uygulamanın kesin dini hüküm veya resmî sertifika vermediğini, kaynaklı bilgilendirme sunduğunu en başta netleştirin.
2. **Profilde Kişisel Alerjen & Diyet Seçimi (1 dk):**
   - **Profil → Beslenme Tercihlerim**'den örnek 1–2 alerjen seçin (ör. **Süt** veya **Glüten**). *(Sunum sonunda test tercihlerini temizleyin.)*
   - Aynı ekranda **TR / EN / AR (RTL)** arayüz dili desteğini kısaca belirtin.
3. **Canlı Barkod Tarama & Paketli Ürün Analizi (2 dk):**
   - Ana sayfadaki yeşil **Barkod Tara** kutusundan gerçek bir ambalaj barkodunu tablet kamerasıyla okutun *(ör. `3017620422003` veya yanınızdaki bir ürün)*.
   - Sonuç ekranında:
     - Renk + simge + metinli durum bandını (kırmızı / sarı / yeşil),
     - Üstte otomatik çıkan **kırmızı kişisel alerjen uyarı kartını**,
     - Ayrı gösterilen **Kaynak Alerjenleri** ve **Sertifika Bilgisi** kartlarını,
     - Özgün içindekiler metni, tıklanabilir **E-Kod çipleri** ve **Tam Metin Çevirisi** akışını gösterin.
   - Barkod veritabanında yoksa uygulamanın yanlış "temiz" demediğini, doğrudan **Etiket Fotoğrafı / OCR** yoluna yönlendirdiğini vurgulayın.
4. **E-Kod Sözlüğü & Genişletilmiş Hassasiyet Kuralları (1 dk):**
   - Ana sayfadaki **E-Kod Sözlüğü** (çevrimdışı) ekranında **`E120`** (Karmin/Koşnil — ⛔ Kısıtlı), **`E471`** / **`E441`** (⚠ Şüpheli — Kaynak gerekli) ve **`E330`** / **`E440`** (✓ Düşük Risk Notu) ayrımını gösterin.
5. **Etiket / Menü Fotoğrafı OCR & Çok Dilli Soru Kartları (2 dk):**
   - Mavi **Etiket Oku** veya kehribar **Menü Okut** kutusunu açın; `1 Çekim → 2 Metin Kontrolü → 3 Sonuç` akışını ve isteğe bağlı *Kontrastı Artır* seçeneğini gösterin.
   - Okunan metni kullanıcı onayından geçirdikten sonra analiz + alerjen uyarısı + **İşletmeye Ne Sorayım?** soru kartlarını ve cihaz seslendirmesini (`🔊`) gösterin.
   - **Asya / Yabancı Ürün Sorusu Hazırlığı:** Barkod taramanın global olduğunu, OCR'ın Çince/Japonca/Korece/Hintçe alfabelerini cihazda okuyabildiğini; ancak kural motorunun yalnızca doğrulanan 4 dilde (TR/EN/FR/DE) analiz yaptığını, bilmediği dilde yanlış "güvenli" yerine *"Yetersiz bilgi"* döndüğünü açıklayın.
6. **Favorilerde Güvenli / Şüpheli Kişisel Listeler & Alternatif Öneriler (1 dk):**
   - Bir ürünü **Güvenli Listem** veya **Şüpheli Listem**'e kaydedin, **Favoriler** sekmesinde filtreleyip tek dokunuşla listeler arası taşıyın (*"Eski kayıtlar onay değildir"* uyarısını gösterin).
   - Yerel katalog ürün detayında **Alternatif Ürünler** akordeonunu ve kaynaklı öneri kartlarını gösterin *(demo kayıtların açıkça DEMO işaretli olduğunu belirtin)*.
7. **Harita/Seyahat, Sertifika Belge İnceleme & Topluluk Oylaması (1,5 dk):**
   - **Harita** aramasının açık kullanıcı onayıyla çalıştığını ve OSM etiketinin resmî sertifika olmadığını gösterin.
   - **Topluluk** ekranında (web veya mobil Deneyimler) yeni **% oran çubuğunu** (`%X Yararlı · %Y Güncel değil`), 3 kutulu katkı istatistiği ve **görsel rozet kartlarını** gösterin. *(Gösterim için gönderi yaparsanız TEST yazın ve sonrasında geri çekin.)*

---

## 3. Kapsam ve Dürüstlük Sınırları (Hoca Sorularına Net Yanıtlar)

- Tüm dünya barkodlarının Open Food Facts'te bulunması garanti değildir; bulunmayanlarda OCR/elle giriş yolu sunulur.
- OCR 5 başlangıç alfabesiyle (Latin, Çince, Japonca, Korece, Devanagari) sınırlıdır; Arapça/Kiril OCR yoktur.
- İçerik kural motoru TR/EN/FR/DE dillerinde çalışır; diğer dillerde çeviri olmadan hüküm üretilmez.
- Yerel OPUS çeviri modeli EN→TR için kuruludur; makine çevirisi hata yapabilir, özgün metin her zaman korunur.
- Kişisel alerjen/diyet filtreleri sınırlı sözlük ve kaynak etiketlerine dayanır; klinik alerjensizlik veya çapraz temas yokluğu garantisi değildir.
- Resmî helal sertifikaları için tek bir küresel otomatik doğrulama API'si yoktur; logo, belge yükleme veya topluluk oyu sertifika yerine geçmez.
- Gerçek push bildirimleri, doğrulanmış bulut kullanıcı hesabı ve herkese açık canlı yayın bu öğrenci prototipinin dışındadır.

**Durdurma:** Visual Studio için `Shift+F5`; komut satırındaki web/çeviri servisi için `Ctrl+C`. Yönetici parolasını sunum ekranında göstermeyin.
