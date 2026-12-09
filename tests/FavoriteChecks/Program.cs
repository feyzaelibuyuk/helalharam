using HelalRehber.Shared;
using System.Text.Json;
var items = new List<FavoriteItem>();
void Check(bool ok, string reason) { if (!ok) throw new Exception(reason); }
Check(FavoriteList.Add(items, new("catalog", "1", "Demo", "Marka")), "Yerel ürün eklenemedi");
Check(FavoriteList.Add(items, new("off", "3017620422003", "Nutella", "Ferrero")), "OFF eklenemedi");
Check(FavoriteList.Add(items, new("off", "3017620422003", "Yeni ad", "Ferrero")) && items.Count == 2, "Tekrar ekleme çoğaldı");
var saved = FavoriteList.Read(JsonSerializer.Serialize(items));
Check(saved.Count == 2 && saved[0].Name == "Yeni ad", "Kayıt tekrar okunamadı");
Check(saved[0].Url == "/off?barcode=3017620422003", "OFF bağlantısı yanlış");
Check(saved[1].Url == "/products/1", "Yerel bağlantı yanlış");
Check(FavoriteList.Read("{broken").Count == 0, "Bozuk kayıt çökertti");
Check(FavoriteList.Read("[{\"Kind\":\"off\",\"Id\":\"javascript:alert(1)\",\"Name\":\"x\",\"Brand\":\"x\"}]").Count == 0, "Geçersiz bağlantı kabul edildi");
Check(!FavoriteList.Add(items, new("other", "1", "x", "x")), "Bilinmeyen kaynak kabul edildi");
items.Clear();
for(var i=1; i<=20; i++) Check(FavoriteList.Add(items, new("catalog", i.ToString(), "x", "x")), "Limit erken doldu");
Check(!FavoriteList.Add(items, new("catalog", "21", "x", "x")) && items.Count == 20, "Limit aşımı");
items.Clear();
for(var i=1;i<=20;i++) FavoriteList.Add(items,new("catalog",i.ToString(),new string('食',70),new string('食',40)));
Check(JsonSerializer.Serialize(items).Length <= 4000, "Çerez boyutu aşımı");

// Güvenli / Şüpheli kişisel liste ayrımı kontrolleri
items.Clear();
Check(FavoriteList.Add(items, new("catalog", "1", "Sütaş Yoğurt", "Sütaş", FavoriteList.TagSafe)), "Güvenli listeye eklenemedi");
Check(FavoriteList.Add(items, new("off", "3017620422003", "İthal Jelibon", "Marka", FavoriteList.TagUncertain)), "Şüpheli listeye eklenemedi");
Check(FavoriteList.Filter(items, FavoriteList.TagSafe).Count == 1, "Güvenli filtre hatalı");
Check(FavoriteList.Filter(items, FavoriteList.TagUncertain).Count == 1, "Şüpheli filtre hatalı");
Check(FavoriteList.SetTag(items, "catalog", "1", FavoriteList.TagUncertain) && FavoriteList.Filter(items, FavoriteList.TagUncertain).Count == 2, "Liste etiketi değiştirilemedi");
var legacy = FavoriteList.Read("[{\"Kind\":\"catalog\",\"Id\":\"5\",\"Name\":\"Eski Kayıt\",\"Brand\":\"Marka\"}]");
Check(legacy.Count == 1 && legacy[0].ListTag == FavoriteList.TagSafe, "Eski JSON geriye dönük uyumlu okunmadı");
Check(FavoriteList.NormalizeTag("unknown") == FavoriteList.TagSafe, "Geçersiz etiket güvenli varsayılana dönmedi");

Console.WriteLine("PASS: kalıcılık, tekrar kayıt, kaynak ayrımı, Güvenli/Şüpheli liste ayrımı, güvenli bağlantılar, bozuk veri ve depolama sınırları.");
