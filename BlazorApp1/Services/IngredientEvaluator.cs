using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace BlazorApp1.Services;

// Değişmez (Immutable) veri taşıma nesneleri (C# record — DTO katmanı)
public sealed record IngredientFinding(string RuleId, string Ingredient, string MatchedText,
    string Severity, string Reason, string SourceTitle, string SourceUrl);
public sealed record IngredientAssessment(string Status, string Summary, string RuleVersion,
    string Profile, bool LanguageSupported, string Coverage, List<IngredientFinding> Findings);
public sealed record IngredientInput(string? Ingredients, string? Language);

// ============================================================================
// İçindekiler Kural Motoru (IngredientEvaluator)
// Etiket metnini normalize eder (Türkçe/Avrupa aksanlarını temizler), 14 Regex kuralı
// (domuz türevi, E120 karmin, E441 jelatin, E471, E422, E920, etanol vb.) ile tarar.
// Ayrıca "içermez / without / free" gibi olumsuzlama ifadelerini ve "eser miktarda" uyarılarını ayırır.
// ============================================================================
public static class IngredientEvaluator
{
    public const string Version = "helal-source-check/1.1";
    public const string Profile = "Helal · DHCE/IFANCA kaynak kontrolü yaklaşımı";
    private const string Dhce = "https://halalcertification.ie/certification-requirements/";
    private const string Ifanca = "https://ifancahalal.pk/faqs/?include_category=general-halal";
    private const string Coverage = "Sınırlı içerik kuralları: TR/EN/FR/DE (E120, E322, E422, E441, E471, E472, E476, E481, E542, E627/631/635, E904, E920/921, E1510 dahil). Üretim, kesim ve sertifika doğrulaması yapılmaz. Bulgu olmaması helal onayı değildir.";
    private sealed record Rule(string Id, string Name, string Pattern, string Severity, string Reason, string SourceTitle, string SourceUrl);
    private static readonly Rule[] Rules =
    [
        new("pork", "Domuz türevi", "domuz(?: eti| yagi| jelatini)?|pork(?: fat| gelatin)?|porcine|porc|saindoux|schweinefleisch|schweinefett|schweinegelatine", "restricted",
            "Bu profilde domuz ve domuz türevleri kısıtlıdır. Eşleşme etiket metnine dayanır; gerçek kayıt ayrıca kontrol edilmelidir.", "DHCE — yasaklı hayvansal kaynaklar", Dhce),
        new("e120", "E120 / Karmin (Koşnil)", "e[ -]?120|karmin(?:i|ik asit)?|kosnil|carmine|cochineal|carminic acid|cochenille|karminsaure|echtes karmin", "restricted",
            "E120 (karmin/koşnil) böcek kaynaklı kırmızı renklendiricidir. Bu helal profilinde kısıtlı katkı olarak işaretlenir.", "DHCE — yasaklı hayvansal ve böcek kaynakları", Dhce),
        new("gelatin", "Jelatin (E441)", "jelatin(?:i)?|gelatin(?:e)?|gelatine|gelatines|e[ -]?441", "uncertain",
            "Jelatinin (E441) hayvansal kaynağı ve gerekli üretim/kesim bilgisi kayıttan doğrulanmadı. Jelatin tek başına kesin haram sınıflaması değildir.", "DHCE — belirsiz kaynaklı içerikler", Dhce),
        new("e471", "E471 / mono ve digliseritler", "e[ -]?471|mono[ -]*(?:(?:and|ve|et|und)[ -]*)?di[ -]*glycerides?|diglycerides?|monoglycerides?|mono(?:-| )?(?:ve )?digliseritler|digliseritler", "uncertain",
            "Mono/digliseritler bitkisel veya hayvansal kaynaklı olabilir. Kaynak belirtilmeden bu katkı kesin sınıflandırılmaz.", "IFANCA — mono/digliseritler", Ifanca),
        new("e472", "E472a–f / mono ve digliserit esterleri", "e[ -]?472[a-f]?", "uncertain",
            "E472 grubu emülgatörler bitkisel veya hayvansal yağlardan üretilebilir. Kaynak belirtilmeden kesin sınıflandırılmaz.", "IFANCA — mono/digliserit esterleri", Ifanca),
        new("e422", "E422 / Gliserol (Gliserin)", "e[ -]?422|gliserol|gliserin|glycerol|glycerin(?:e)?|glyzerin", "uncertain",
            "Gliserol (E422) bitkisel, sentetik veya hayvansal yağ kaynaklı olabilir. Kaynak belirtilmeden kesin sınıflandırılmaz.", "IFANCA — gliserin kaynakları", Ifanca),
        new("e476_481", "E476 / E481 emülgatörleri", "e[ -]?476|e[ -]?481", "uncertain",
            "Bu emülgatörlerin yağ asidi veya gliserol kaynağı bitkisel ya da hayvansal olabilir; üreticiden teyit gerekir.", "IFANCA — emülgatör kaynakları", Ifanca),
        new("e542", "E542 / Yenilebilir kemik fosfatı", "e[ -]?542|kemik fosfati|(?:edible )?bone phosphate|knochenphosphat", "uncertain",
            "E542 doğrudan hayvansal kemik kökenlidir; hangi hayvandan ve nasıl kesimle elde edildiği kayıttan doğrulanmadı.", "DHCE — hayvansal kaynaklı katkılar", Dhce),
        new("e627_631_635", "E627 / E631 / E635 lezzet artırıcılar", "e[ -]?627|e[ -]?631|e[ -]?635|disodyum inosinat|disodyum guanilat|disodium inosinate|disodium guanylate|disodium 5'-?ribonucleotides?", "uncertain",
            "Bu ribonükleotid lezzet artırıcılar mikrobiyal/bitkisel fermantasyon veya hayvansal/balık kaynaklı olabilir; kaynak teyidi gerekir.", "IFANCA — lezzet artırıcılar", Ifanca),
        new("e904", "E904 / Şellak", "e[ -]?904|sellak|shellac|schellack|gomme-laque", "uncertain",
            "E904 (şellak) böcek salgısından elde edilen parlatıcıdır ve etanol çözücü içerebilir; helal standartları arasında hassasiyet konusudur.", "DHCE — parlatıcılar ve böcek kaynakları", Dhce),
        new("e920", "E920 / E921 — L-Sistein / L-Sistin", "e[ -]?920|e[ -]?921|l-?sistein|l-?sistin|l-?cysteine|l-?cystine", "uncertain",
            "L-Sistein/L-Sistin hayvansal tüy/kıl, insan saçı veya mikrobiyal fermantasyon kaynaklı olabilir. Kaynak belirtilmeden kesin sınıflandırılmaz.", "IFANCA — L-sistein kaynakları", Ifanca),
        new("lecithin", "Lesitin (E322)", "lesitin(?:i)?|lecithin(?:s|e|es)?|lezithin|e[ -]?322", "uncertain",
            "Lesitinin kaynağı açıkça belirtilmemiş. Soya veya bitkisel kaynak beyanı, hayvansal kaynak belirsizliğini azaltır; ürün sertifikasını doğrulamaz.", "IFANCA — lesitin kaynakları", Ifanca),
        new("flavour", "Aroma", "aroma verici(?:ler)?|aromalar|aromes?|flavou?r(?:ing)?s?|aromastoffe", "uncertain",
            "Aromanın kaynak ve taşıyıcı bilgisi bu metinden doğrulanamıyor. Bu bir kaynak belirsizliği uyarısıdır.", "DHCE — aroma ve katkı kaynakları", Dhce),
        new("ethanol", "Etil alkol / etanol (E1510)", "etil alkol|ethyl alcohol|ethanol|etanol|alcool ethylique|e[ -]?1510", "uncertain",
            "Etanol (E1510) ifadesi bulundu; miktar, kullanım ve işlem bilgisi bilinmiyor. Seçilen profil için ek kaynak kontrolü gerekir.", "DHCE — alkol ve üretim kaynakları", Dhce)
    ];

    public static IngredientAssessment Evaluate(string? ingredients, string? language)
    {
        var text = ingredients?.Trim() ?? "";
        var lang = (language ?? "").Trim().ToLowerInvariant().Split('-', '_')[0];
        var supported = lang is "tr" or "en" or "fr" or "de";
        var findings = new List<IngredientFinding>();
        IngredientAssessment Result(string status, string summary) => new(status, summary, Version, Profile, supported, Coverage, findings);
        if (text.Length == 0) return Result("Yetersiz bilgi", "İçindekiler metni yok; değerlendirme yapılamadı.");
        if (text.Length > 12000) return Result("Yetersiz bilgi", "İçerik metni 12.000 karakter sınırını aşıyor.");
        if (!supported) return Result("Yetersiz bilgi", "Bu içerik dili henüz desteklenmiyor veya belirtilmemiş. Özgün metin korunur; çeviri olmadan uygunluk çıkarımı yapılmaz.");
        foreach (var segment in Regex.Split(text, @"[,;\r\n]"))
        {
            var normalized = Normalize(segment);
            foreach (var rule in Rules)
            {
                foreach (Match match in Regex.Matches(normalized, $@"(?<![\p{{L}}\p{{N}}])(?:{rule.Pattern})(?![\p{{L}}\p{{N}}])", RegexOptions.CultureInvariant))
                {
                var severity = rule.Severity;
                var reason = rule.Reason;
                // Bir 'içermez' beyanı diğer malzeme veya bulguları geçersiz kılamaz.
                var before = normalized[..match.Index];
                var after = normalized[(match.Index + match.Length)..];
                var negated = Regex.IsMatch(before, @"(?:^|[\s:(])(?:no|without|sans|ohne|kein|keine)\s+(?:(?!\b(?:but|mais|aber|ancak|except|sauf)\b).)*$") ||
                    Regex.IsMatch(after, @"^\s*(?:-?free|icermez|yok|frei|enthalten nicht)(?!\p{L})");
                if (negated)
                { severity = "declaration"; reason = "İçermez beyanı bulundu. Bu beyan kaynakta yazılıdır; sertifika veya bağımsız doğrulama değildir."; }
                else if (Regex.IsMatch(before, @"(?:may contain|peut contenir|eser miktarda)\s*$"))
                { severity = "uncertain"; reason = "Olası içerik/iz beyanı bulundu; kesin mevcut bileşen gibi sınıflandırılmadı."; }
                else if (rule.Id is "e471" or "e472" or "e422" or "e476_481" or "lecithin" or "e627_631_635" or "e920")
                {
                    const string plant = "(?:bitkisel|vegetable|vegetal(?:e|es)?|pflanzlich(?:e|en|er)?)";
                    const string soy = "(?:soya|soy|soja|sunflower|aycicegi|tournesol|sonnenblumen)";
                    const string microbial = "(?:mikrobiyal|microbial|ferment(?:e|ed|ation|asyon)|maya|yeast|levure|hefe)";
                    var allowed = rule.Id switch
                    {
                        "lecithin" => $"(?:{plant}|{soy})",
                        "e627_631_635" or "e920" => $"(?:{plant}|{microbial})",
                        _ => plant
                    };
                    var qualified = Regex.IsMatch(before, $@"(?<!\p{{L}}){allowed}\s*(?:kaynakli\s*)?$") ||
                        Regex.IsMatch(after, $@"^\s*[\(\[]?\s*(?:(?:from|of|de|aus)\s+)?{allowed}(?!\p{{L}})");
                    if (qualified)
                    { severity = "declaration"; reason = "Bu bileşenin aynı metin parçasında bitkisel/soya/mikrobiyal kaynak beyanı var. Beyan kayıtlıdır; bağımsız ürün uygunluğu doğrulaması değildir."; }
                }
                if (findings.Any(f => f.RuleId == rule.Id && f.Severity == severity && f.MatchedText == segment.Trim())) continue;
                findings.Add(new(rule.Id, rule.Name, segment.Trim(), severity, reason, rule.SourceTitle, rule.SourceUrl));
                }
            }
        }
        if (findings.Any(f => f.Severity == "restricted")) return Result("Seçilen profile göre uygun değil", "Etiket metninde bu profilin kısıtladığı bir içerik eşleşti. Gerekçe ve kaynakları inceleyin.");
        if (findings.Any(f => f.Severity == "uncertain")) return Result("Şüpheli gıda", "Kaynağı veya kullanım bilgisi doğrulanmamış içerikler bulundu. Paketli ürün için belirsizlik ve gerekçe gösterilir.");
        return Result("İncelenen kurallarda risk bulunmadı", "Bu sınırlı kural listesinde kısıtlı veya belirsiz içerik eşleşmedi. Bu sonuç helal onayı veya sertifika değildir.");
    }
    private static string Normalize(string value)
    {
        var result = new StringBuilder();
        foreach (var c in value.Normalize(NormalizationForm.FormD))
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                result.Append(c == 'ı' ? 'i' : char.ToLowerInvariant(c));
        return result.ToString().Normalize(NormalizationForm.FormC);
    }
}
