# Arayüz dilleri — ilk çeviri seti

Web üst bölümünden, mobil Profil ekranından Türkçe / English / العربية seçilir. Web seçimi 365 günlük HttpOnly SameSite=Lax helal-ui-language çerezinde, mobil seçim ui-language Preferences kaydında saklanır. Geçersiz/bilinmeyen değer Türkçeye döner. Arapça sağdan sola düzen kullanır. Dil değişimi ana ekranı/Profili yeniden oluşturur; kaydedilmemiş form metninin kaybolabileceği uygulamada belirtilir. Mobil aynı tercihle yeniden açılır.

Shared/UiCatalog.cs ortak metin kaynağıdır. Metin anahtarları yalnız arayüz noktalarında kullanılır; ürün adı/içerik, OCR metni, kullanıcı gönderisi, sertifika ve değerlendirme kaynağı otomatik çevrilmez. Arayüz dili OCR alfabe modelini veya içerik değerlendirme dilini değiştirmez.

Çevrilen ilk kapsam: ortak web gezinmesi/dil seçimi, web katalog ana ekranı, geri bildirim formu temel etiketleri; mobil sekmeler, katalog temel eylemleri, Profil kontrolleri/açıklamaları, OCR kontrolleri ve temel mesajları, geri bildirim formu temel kontrolleri. EN/AR kullanıcıya çevrilmemiş ekran ve verilerin özgün dilinde kalabileceği açıklanır. Yönetim ekranları, gizlilik açıklamasının tamamı, bazı hata/sayı/bilgi mesajları ve eski demo ekranları henüz Türkçe olabilir. Bu branch tüm arayüzün çevirisini bitirmez. Trello 24 devam eder.

Web /language POST antiforgery ve izin verilen üç dil listesiyle korunur; haricî geri dönüş URL'si kabul edilmez. Kullanıcı dili global değişkende veya sunucu culture'ında tutulmaz; scoped WebUi her bağlantının kendi çerezinden okuyup saklar. Kodlar/kaynak değerler arayüz dilinden bağımsızdır.

Arapça çeviriler temel arayüz setidir; anadili Arapça olan kullanıcıyla terminoloji ve cihaz yerleşimi kontrolü gerekir. Bu seçim tam etiket/menü çevirisi veya Arapça OCR desteği sağlamaz; bunlar ayrı işlerdir.

## Doğrulama

İlk çeviri setindeki 139 ortak metin anahtarında üç dilin her biri doluydu ve anahtarlar benzersizdi; bu sayı sonradan eklenen metin anahtarlarını kapsamaz. İlk AdminHttpChecks çalışmasında mevcut yönetim/geri bildirim akışları ile dil CSRF, kalıcı çerez, EN/LTR, AR/RTL, geçersiz dil, oturum ayrımı ve kaynak ürün değişmezliği geçti. Son HTML etiket düzeltmelerinden sonra test tekrarında Windows Uygulama Denetimi test DLL'sini engelledi; koruma değiştirilmedi, bu tekrar tamamlandı sayılmadı.

Son web çıktısı bağımsız izole HTTP kontrolünde TR/EN/AR, kalıcılık, CSRF, geçersiz çerezde Türkçe geri dönüş, başka oturuma sızmama, sabit yerel yönlendirme, geri bildirim formu çevirisi ve kaynak ürünün aynı kalmasını geçti. Web derlemesi 0 hata/0 uyarı. Arapça sayfa tarayıcıda açılıp RTL yerleşimi, üst bölüm ve logo yönü görsel kontrol edildi. İzole test verileri .verification/ui-visual altında; gerçek kullanıcı dil çerezi değiştirilmedi.

Mobil dil seçimi/restart/izin pencereleri ve RTL dokunma akışları kullanıcıyla elle doğrulanmalı. Tüm ekranlar çevrilmediği için Trello 24 henüz tamamlanmaz.

Son Android TestBuild 0 hata ve mevcut 4 XA4301 OCR uyarısıyla tamamlandı. Güncel APK emülatöre başarıyla kuruldu; hata ayıklayıcı olmadan açılışta işlem çalışıyor ve AndroidRuntime çökme kaydı yok. Dil seçme/uygulama yeniden açma dokunma testi henüz yapılmadı.

Profil ekranındaki beslenme tercihleri, keşif araçları, bildirim açıklaması, eski kişisel not uyarısı, bağlantı kontrolü ve sürüm satırı TR/EN/AR kaynak anahtarlarına taşındı. Menü, Deneyimler ve Profil sekme sayfalarına seçili dilin metin yönü açıkça uygulanır. Menü ve Deneyimler sekmelerinin ilk açıklama/düğme seti bu çalışmada çevrildi; ürün/yemek detayları, diğer alt ekranlar ve mobil dil seçimi/yeniden açma/RTL dokunma testi hâlâ açıktır. Trello 24 tamamlanmış sayılmaz.

Menü ve Deneyimler sekmelerinin açıklamaları, giriş alanları, düğmeleri, yerel taslak durumları ve soru kartı ekranının ses durumu mesajları da TR/EN/AR anahtarlarına taşındı. Menü soru önerileri için kaynak dil TR/EN/FR/DE veya Diğer olarak ayrıca seçilir; diğer seçiminde sınırlı temel öneriler sunulur. Soru önerileri Türkçedir; İngilizce/Arapça arayüzde bu sınırlama açıklanır ve çok dilli sabit soru kartına yönlendirme sunulur. Deneyim taslağı cihazda kalır ve sunucuya gönderilmez. Sertifika formu, diğer alt ekranlar ve dil seçimi/yeniden açma/RTL dokunma kontrolleri sonraki işlerdir.

Ürün ve yemek detay ekranlarının başlıkları, sabit alan etiketleri, uyarıları, durum mesajları, butonları ve RTL yönü TR/EN/AR dil kataloğuna bağlandı. Ürün/yemek adları, içerik beyanları, kaynak notları ve sunucudan gelen değerlendirme/alternatif metinleri özgün haliyle bırakılır; otomatik çevrilmez. Düzeltme önerisi formunun alanları, durumları, doğrulama mesajları ve RTL yönü de TR/EN/AR oldu.

Topluluk, Paylaşımlarım, yeni paylaşım ve bildirim sayfalarının sabit web metinleri TR/EN/AR oldu; mobil WebView seçili dili izin verilen üç dil ile sınırlı yerel endpoint üzerinden kalıcı dil çerezine aktarır ve yalnızca sabit topluluk rotalarına yönlenir. Paylaşımlardaki kullanıcı metinleri çevrilmez ve özgün dilinde kalır. Mobil bağlantı kontrolü ve topluluk WebView kabuğu da aynı arayüz dilini kullanır.

Sertifika kaynakları ve isteğe bağlı belge formu ekranındaki sabit açıklama, seçimler, alanlar, dosya/kamera durumları ve doğrulama mesajları TR/EN/AR oldu; Arapça yönü uygulanır. Kuruluş adları/kodları ve kullanıcı seçtiği dosya adı değiştirilmez. Sertifika incelemesi yöneticiye özeldir; kullanıcıya otomatik helal/sertifika onayı verilmez. Diğer alt ekranlar ve mobil dil seçimi/yeniden açma/RTL dokunma kontrolleri hâlâ açık işlerdir.

Tam metin çeviri ekranının alanları, dil yükleme/çeviri durumları, doğrulama, servis uyarıları, sonuç başlıkları ve güvenlik açıklamaları TR/EN/AR oldu. OCR ekranındaki kalan kamera/seçim, analiz durumu ve menü soru kartı eylemleri de çevrildi. OCR/çeviri metni, analiz bulguları, ürün adları ve kaynak içeriği otomatik çevrilmez; çeviri kaynağı ve hedefi kendi yönünde gösterilir. Emülatör üzerinde dil seçimi ve RTL görünümü ayrıca kontrol edilmelidir.

29 Kasım 2026: Android C# derlemesi `helalharam.dll` üretti. Tam APK paketlemesi, kullanıcı profilindeki `textrecognitionkorean-16.0.1.aar` dosyasının ZIP olmamasıyla durdu. Ayrı geçici indirme önbelleğiyle tekrar denemede indirme tamamlanmadı; global bozuk dosyaya dokunulmadı. Bu değişiklik için APK veya Android ekran doğrulaması yapılmış sayılmaz.

29 Kasım 2026: Ürün ve yemek detay ekranları için Android `Compile` hedefi başarıyla tamamlandı. Bu derleme tam APK üretimi veya emülatörde görsel/doğrultu kontrolü değildir.

29 Kasım 2026: Düzeltme formu eklemesinden sonra Android `Compile` hedefi başarıyla tamamlandı. APK ve formun cihazdaki görünümü henüz kontrol edilmedi.

29 Kasım 2026: Topluluk web sayfaları için `dotnet build BlazorApp1/BlazorApp1.csproj --no-restore` başarıyla tamamlandı (0 hata, 0 uyarı). Android `Compile` hedefi de başarıyla tamamlandı. Bu kontroller emülatörde RTL, cookie aktarımı veya gönderim akışını elle doğrulamaz.

29 Kasım 2026: Sertifika formu yerelleştirme değişikliğinden sonra Android `Compile` hedefi başarıyla tamamlandı. APK üretimi ve kamera/dosya seçme akışı cihazda doğrulanmadı.

29 Kasım 2026: OCR/çeviri ekranı değişikliğinden sonra Android `Compile` hedefi başarıyla tamamlandı. APK üretimi ve ekrandaki dil/yön davranışı emülatörde doğrulanmadı.

29 Kasım 2026: Seyahat/harita web sayfası ve yerel MAUI kabuğunun sabit arayüz yazıları TR/EN/AR dil kataloğuna bağlandı; Android WebView seçili dili sabit `/travel` rotasına yönlenen yerel dil endpoint'iyle aktarır. OSM/GeoNames adları, işletme ve adres bilgileri kaynak dilinde tutulur. Harita durumu/arıza mesajları çevrilir; OSM topluluk etiketi sertifika doğrulaması olarak sunulmaz. Web derlemesi 0 hata/0 uyarı; Android `Compile` hedefi başarılı. APK üretimi, emülatörde dil/RTL/konum akışının elle kontrolü bu değişiklikte yapılmadı.

29 Kasım 2026: Hata ve sayfa bulunamadı ekranlarının başlık, açıklama, geri dönüş bağlantısı ve takip kodu etiketleri TR/EN/AR dil kataloğuna bağlandı; hata takip kimliği değiştirilmeden gösterilir. Gizlilik bildiriminin tüm bölümleri ve yönetim ekranları ayrı açık işlerdir.

29 Kasım 2026: Web Favorilerim ve Alerjen/diyet tercihleri sayfalarının sabit metinleri TR/EN/AR oldu; Arapça RTL etkin. Alerjen adları seçili dilde gösterilirken formda kaydedilen kimlikler, kullanıcı yazdığı ek içerikler, ürün adları/markalar ve kaynak kayıtları değiştirilmez. Tarayıcı depolama ve sınırlı filtre kapsamı açıklamaları çevrilmiştir.

29 Kasım 2026: Gizlilik bildirimindeki tüm bölümler İngilizce ve Arapça karşılıklarıyla gösterilir; Türkçe kaynak değişmeden korunur. Arayüz yönü seçili dile göre LTR/RTL olur. Çeviriler kaynak metindeki mevcut veri akışını ve saklama sürelerini aktarmak içindir; yayın öncesi uygulamanın gerçek davranışıyla karşılaştırılıp profesyonel dil/gizlilik incelemesinden geçirilmelidir.

29 Kasım 2026: Yönetici giriş ve ana inceleme kuyruğu ekranlarının sabit metinleri TR/EN/AR oldu; Arapça RTL uygulanır. Durum, kayıt türü ve alan kodları seçili dilde etiketlenirken başvuru metinleri, hedef adları, bağlantılar ve karar notları özgün haliyle kalır. Diğer admin liste/detay sayfaları sonraki kapsamdadır.

29 Kasım 2026: Yönetici geri bildirim, sertifika kuyruğu ve topluluk listesi TR/EN/AR diline bağlandı; Arapça RTL uygulanır. Kullanıcı açıklamaları, adlar, kurum kodları ve kayıt içerikleri kaynak hâlinde kalır; kategori ve durum etiketleri çevrilir. Yönetim detay ekranları ayrı kapsamdır.

29 Kasım 2026: Yönetici düzeltme, sertifika ve topluluk karar detayları TR/EN/AR oldu; form durumları ve karar doğrulama işleyişi değişmedi. Arapça RTL uygulanır. Gönderi/başvuru metinleri, isimler, kaynak adresleri ve yönetici notları kaynak dilinde gösterilir. Dil kataloğunda daha önce farklı ekranlarda farklı anlamla kullanılan birkaç anahtar ayrıştırıldı; aynı sözlük anahtarı yalnız bir kez tanımlanır.

29 Kasım 2026: Web çok dilli soru kartları ekranındaki yönergeler, seçimler, kategori başlıkları ve tarayıcı seslendirme durumları TR/EN/AR oldu; RTL arayüz yönü uygulanır. İşletmeye gösterilen sabit soru cümlesi seçilen 10 dilden alınır, UI diliyle değiştirilmez. Ses yalnız cihazdaki yerel tarayıcı seslerini kullanır.

29 Kasım 2026: Sertifika kaynak dizini ve belge inceleme formu TR/EN/AR oldu; Arapça RTL uygulanır. Kuruluşların resmî adları/kodları, bağlantılar ve formda girilen değerler özgün kalır; kaynak amacı/bölgesi ile form durumları çevrilir. Gönderim/validasyon sunucusu değişmedi; JS yalnız HTTP durumlarını yerelleştirilmiş kullanıcı mesajlarına eşler.

29 Kasım 2026: Web içerik değerlendirme formunun sabit metinleri, güvenlik açıklaması ve giriş etiketleri TR/EN/AR dil kataloğuna bağlandı; Arapça RTL uygulanır. Girilen içerik ve kural/alerjen değerlendirme açıklamaları otomatik çevrilmez; değerlendirme metinlerinin şu an Türkçe olduğu ekranda belirtilir.

29 Kasım 2026: Etiket/menü çeviri formu, durum ve hata metinleri, sonuç başlıkları ve bilinen uyarılar TR/EN/AR dil kataloğuna bağlandı; Arapça RTL uygulanır. Özgün/çevrilmiş etiket metni, kaynak bulguları ve değerlendirme ayrıntıları kaynak halinde tutulur; dil sınırı kullanıcıya açıklanır.

6 Aralık 2026: Restoran/yemek detay ekranının sabit başlıkları, alan etiketleri, durum ve bağlantıları TR/EN/AR oldu; Arapça RTL uygulanır. Kayıt adı, işletme, içerik ve kaynak gibi özgün veriler otomatik çevrilmez; soru önerilerinin Türkçe olduğu açıklanır.

6 Aralık 2026: Bilgi düzeltme formunun etiketleri, durum ve doğrulama mesajları TR/EN/AR dil kataloğuna bağlandı; Arapça RTL uygulanır. Kayıt adı ve kullanıcı önerisi özgün metin olarak kalır.

6 Aralık 2026: Geri bildirim formundaki TR/EN/AR metinleri tamamlandı; Arapça RTL, alan doğrulamaları ve gönderim sonucu yerelleştirildi. Kullanıcının yazdığı açıklama çevrilmez.

6 Aralık 2026: Ana sayfaya seçili arayüz dilinin yönü uygulandı; üst bağlantılar, sayfa başlığı ve ülke filtresi hatası mevcut TR/EN/AR kataloğuna bağlandı. Ürün/yemek kayıtları özgün kalır.

7 Aralık 2026: Open Food Facts barkod sorgu sayfasının başlangıç formu TR/EN/AR oldu; Arapça RTL uygulanır. Kaynak ürün verileri özgün kaynaktan geldiği biçimde gösterilir.
