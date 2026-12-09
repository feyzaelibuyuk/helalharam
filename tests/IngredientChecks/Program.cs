using BlazorApp1.Services;
using HelalRehber.Shared;

void Status(string text, string lang, string expected)
{
    var evaluation = IngredientEvaluator.Evaluate(text, lang);
    if (evaluation.Status != expected) throw new Exception($"{text}: {evaluation.Status}, beklenen {expected}");
    if (evaluation.Findings.Any(f => !Uri.IsWellFormedUriString(f.SourceUrl, UriKind.Absolute))) throw new Exception("Kaynak eksik");
}
Status("Şeker, domuz jelatini", "tr", "Seçilen profile göre uygun değil");
Status("Sugar, pork fat", "en", "Seçilen profile göre uygun değil");
Status("Sucre, gélatine", "fr", "Şüpheli gıda");
Status("Zucker, Gelatine", "de", "Şüpheli gıda");
Status("Şeker, E 471", "tr", "Şüpheli gıda");
Status("sugar, E4710", "en", "İncelenen kurallarda risk bulunmadı");
Status("bitkisel yağ, E471", "tr", "Şüpheli gıda");
Status("vegetable oil and E471", "en", "Şüpheli gıda");
Status("vegetable E471", "en", "İncelenen kurallarda risk bulunmadı");
Status("soya lesitini", "tr", "İncelenen kurallarda risk bulunmadı");
Status("lécithines [SOJA)", "fr", "İncelenen kurallarda risk bulunmadı");
Status("vegetable mono- and diglycerides", "en", "İncelenen kurallarda risk bulunmadı");
Status("mono- and diglycerides", "en", "Şüpheli gıda");
Status("lecithin", "en", "Şüpheli gıda");
Status("vegetable E471 and animal E471", "en", "Şüpheli gıda");
Status("soy lecithin and lecithin", "en", "Şüpheli gıda");
Status("natural flavours", "en", "Şüpheli gıda");
Status("sugar alcohol, chocolate liquor", "en", "İncelenen kurallarda risk bulunmadı");
Status("ethyl alcohol", "en", "Şüpheli gıda");
Status("pork-free", "en", "İncelenen kurallarda risk bulunmadı");
Status("sans gélatine", "fr", "İncelenen kurallarda risk bulunmadı");
Status("no pork and gelatin", "en", "İncelenen kurallarda risk bulunmadı");
Status("no pork but gelatin", "en", "Şüpheli gıda");
Status("pork-free; pork fat", "en", "Seçilen profile göre uygun değil");
Status("may contain pork", "en", "Şüpheli gıda");
Status("porcini mushrooms", "en", "İncelenen kurallarda risk bulunmadı");
Status("", "tr", "Yetersiz bilgi");
Status("砂糖, ゼラチン", "ja", "Yetersiz bilgi");
Status("牛奶, 糖", "zh", "Yetersiz bilgi");
Status("우유, 설탕", "ko", "Yetersiz bilgi");
Status("दूध, नमक", "hi", "Yetersiz bilgi");
Status("حليب, سكر", "ar", "Yetersiz bilgi");
Status("zucchero, gelatina", "it", "Yetersiz bilgi");
Status("sugar", "", "Yetersiz bilgi");
Status(new string('a',12001), "tr", "Yetersiz bilgi");
var benign = IngredientEvaluator.Evaluate("un, su, tuz", "tr");
if (benign.Status == "Uygun" || !benign.Summary.Contains("sertifika değildir")) throw new Exception("Olumsuz eşleşme yok diye sertifika üretildi");

// Yeni E-Kod ve hassasiyet kuralları (E120 vb.)
Status("Şeker, E120", "tr", "Seçilen profile göre uygun değil");
Status("Water, carmine, sugar", "en", "Seçilen profile göre uygun değil");
Status("Sucre, cochenille", "fr", "Seçilen profile göre uygun değil");
Status("Zucker, Karminsäure", "de", "Seçilen profile göre uygun değil");
Status("Şeker, E 441", "tr", "Şüpheli gıda");
Status("Su, E422", "tr", "Şüpheli gıda");
Status("bitkisel gliserin", "tr", "İncelenen kurallarda risk bulunmadı");
Status("Un, E472e", "tr", "Şüpheli gıda");
Status("vegetable E472e", "en", "İncelenen kurallarda risk bulunmadı");
Status("Tuz, E542", "tr", "Şüpheli gıda");
Status("Patates, E631", "tr", "Şüpheli gıda");
Status("maya kaynaklı E631", "tr", "İncelenen kurallarda risk bulunmadı");
Status("Şeker, E904", "tr", "Şüpheli gıda");
Status("Un, E920", "tr", "Şüpheli gıda");
Status("microbial L-cysteine", "en", "İncelenen kurallarda risk bulunmadı");
Status("Aroma, E1510", "tr", "Şüpheli gıda");

// E-Kod Sözlüğü arama ve metinden çıkarma kontrolleri
if (ECodeCatalog.All.Count < 20) throw new Exception("E-Kod sözlüğü eksik");
if (!ECodeCatalog.Search("120").Any(x => x.Code == "E120")) throw new Exception("E120 numara araması çalışmadı");
if (!ECodeCatalog.Search("karmin").Any(x => x.Code == "E120")) throw new Exception("E120 ad araması çalışmadı");
if (!ECodeCatalog.Search("cochineal").Any(x => x.Code == "E120")) throw new Exception("E120 İngilizce ad araması çalışmadı");
if (ECodeCatalog.Search("", ECodeCatalog.RiskRestricted).Any(x => x.RiskLevel != ECodeCatalog.RiskRestricted)) throw new Exception("Risk filtresi hatalı");
var extracted = ECodeCatalog.ExtractMentionedCodes("Şeker, E120, E 471, E4710, E-330");
if (extracted.Count != 3 || !extracted.Any(x => x.Code == "E120") || !extracted.Any(x => x.Code == "E471") || !extracted.Any(x => x.Code == "E330"))
    throw new Exception("Metinden E-kod çıkarma hatalı");
if (ECodeCatalog.All.Any(x => !Uri.IsWellFormedUriString(x.SourceUrl, UriKind.Absolute)))
    throw new Exception("E-Kod sözlüğünde geçersiz kaynak URL");
foreach (var key in UiCatalog.Keys)
    foreach (var lang in UiCatalog.Languages)
        if (string.IsNullOrWhiteSpace(UiCatalog.Text(key, lang))) throw new Exception("Boş UI çevirisi: " + key + "/" + lang);

Console.WriteLine("PASS: dil kapsamı, kaynaklı bulgular, belirsizlik, olumsuz beyan, yerel kaynak bağlamı, E-numarası sınırları, E120/E-Kod sözlüğü ve yanlış helal onayının engellenmesi.");
