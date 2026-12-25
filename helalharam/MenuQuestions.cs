using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace helalharam;

// Menü satırı düzeyinde Helal / Haram / Şüpheli bulgu kaydı (OOP immutable record DTO)
public sealed record MenuLineFinding(
    string Line,
    string Severity,          // "restricted" | "uncertain" | "clear"
    string CategoryLabel,     // Örn: "Domuz / Pork Türevi", "Alkol / Şarap", "Et · Kesim Kaynağı"
    string MatchedTerms,      // Etikette/menüde eşleşen kelimeler
    string Reason);

public sealed record MenuAnalysisResult(
    List<MenuLineFinding> Restricted,
    List<MenuLineFinding> Uncertain,
    List<string> ClearLines);

// ============================================================================
// Restoran Menüsü Helal / Haram / Şüpheli Analiz Motoru (Çevrimdışı, Çok Dilli)
// TR, EN, FR, DE, IT, ES, JP menü ifadelerini tek seferde satır satır tarar.
// Olumsuzlama ("pork-free", "no pork", "alcohol-free", "domuz içermez") ve
// yanlış eşleşme ("porcini", "sugar alcohol", "chocolate liquor") koruması içerir.
// ============================================================================
public static class MenuAnalyzer
{
    private sealed record MenuRule(string Category, string Pattern, string Severity, string Reason);

    private static readonly MenuRule[] Rules =
    [
        // --- KIRMIZI: BARİZ HARAM / KISITLI ---
        new("Domuz / Pork Türevi",
            "pulled pork|pork belly|pork chop(?:s)?|pork rib(?:s)?|pork loin|pork shoulder|pork sausage|pork fat|pork gelatin|pork|bacon|ham|prosciutto|pancetta|pepperoni|lard|lardons?|porcine|chorizo|gammon|spareribs|spare ribs|baby back ribs|domuz(?: eti| yagi| jelatini| pastirmasi)?|jambon|porc|saindoux|schwein(?:efleisch|efett|ebraten)?|speck|schinken|maiale|cerdo|jamon|tocino|tonkotsu",
            "restricted",
            "Domuz eti ve domuz türevleri haramdır / bu profilde kesin kısıtlıdır."),
        new("Alkol / Alkollü İçecek veya Sos",
            "red wine|white wine|rose wine|cooking wine|wine sauce|wine|beer|draft beer|craft beer|ale|lager|stout|vodka|whiskey|whisky|bourbon|rum|gin|tequila|brandy|cognac|champagne|prosecco|liqueur|amaretto|baileys|kahlua|marsala|sherry|sake|mirin|hard cider|alcoholic|alcohol|cocktails?|mojito|margarita|sangria|sarap|bira|alkol(?:lu)?|raki|viski|votka|likor|konyak|sampanya|vin rouge|vin blanc|vin|biere|alcool|wein|bier|alkohol|vino|birra",
            "restricted",
            "Alkol veya alkollü içecek/sos ifadesi tespit edildi; haram / kesin kısıtlıdır."),
        new("Böcek Kaynaklı Renklendirici (E120)",
            "e[ -]?120|carmine|cochineal|karmin(?:ik asit)?|kosnil",
            "restricted",
            "E120 (karmin/koşnil) böcek kaynaklı renklendiricidir; bu profilde kısıtlıdır."),

        // --- SARI: ŞÜPHELİ / İŞLETMEYE SORULMALI ---
        new("Et · Kesim Kaynağı Belirsiz",
            "beef|steak|sirloin|ribeye|filet mignon|chicken|turkey|lamb|veal|duck|meatballs?|meat|burgers?|hamburgers?|cheeseburgers?|sausages?|salami|hot dogs?|kebabs?|ribs|brisket|bolognese|ragu|lasagn[ae]|dana|sigir|tavuk|hindi|kuzu|kofte|sucuk|sosis|salam|kavurma|doner|iskender|et(?:li)?|viande|poulet|boeuf|agneau|fleisch|huhn|hahnchen|rind",
            "uncertain",
            "Et veya hayvansal ürün içeriyor; helal kesim/tedarikçi sertifikası ve domuzla ortak ızgara durumu işletmeye sorulmalıdır."),
        new("Jelatin / Et Suyu / Sos Riski",
            "gelatin(?:e)?|jelatin|e[ -]?441|broth|bone broth|meat stock|stock|bouillon|demi-?glace|gravy|tiramisu|panna cotta|marshmallows?|teriyaki|worcestershire|caesar|et suyu|bulyon",
            "uncertain",
            "Jelatin, et suyu, sos veya tatlı bileşeninin hayvansal/alkol kaynağı belirsizdir; işletmeden teyit alınmalıdır.")
    ];

    public static MenuAnalysisResult Analyze(string? rawText)
    {
        var restricted = new List<MenuLineFinding>();
        var uncertain = new List<MenuLineFinding>();
        var clearLines = new List<string>();
        if (string.IsNullOrWhiteSpace(rawText)) return new(restricted, uncertain, clearLines);

        // Satır satır ayır; tek satır girildiyse noktalı virgülle böl.
        var rawLines = rawText.Contains('\n')
            ? rawText.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            : rawText.Split([';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        foreach (var line in rawLines)
        {
            if (line.Length < 2) continue;
            // Sadece fiyat veya kısa başlık satırlarını (örn: "$12.50", "MENU", "---") atla
            if (Regex.IsMatch(line, @"^[\d\s.,$€£₺/\-•*]+$")) continue;

            var normalized = Normalize(line);
            var restrictedMatches = new List<(string Category, string Match, string Reason)>();
            var uncertainMatches = new List<(string Category, string Match, string Reason)>();

            foreach (var rule in Rules)
            {
                var pattern = $@"(?<![\p{{L}}\p{{N}}])(?:{rule.Pattern})(?![\p{{L}}\p{{N}}])";
                foreach (Match m in Regex.Matches(normalized, pattern, RegexOptions.CultureInvariant))
                {
                    if (IsFalsePositiveOrNegated(normalized, m)) continue;
                    if (rule.Severity == "restricted")
                        restrictedMatches.Add((rule.Category, m.Value, rule.Reason));
                    else
                        uncertainMatches.Add((rule.Category, m.Value, rule.Reason));
                }
            }

            if (restrictedMatches.Count > 0)
            {
                var cats = string.Join(" · ", restrictedMatches.Select(x => x.Category).Distinct());
                var terms = string.Join(", ", restrictedMatches.Select(x => x.Match).Distinct());
                var reasons = string.Join(" ", restrictedMatches.Select(x => x.Reason).Distinct());
                restricted.Add(new(line, "restricted", cats, terms, reasons));
            }
            else if (uncertainMatches.Count > 0)
            {
                var cats = string.Join(" · ", uncertainMatches.Select(x => x.Category).Distinct());
                var terms = string.Join(", ", uncertainMatches.Select(x => x.Match).Distinct());
                var reasons = string.Join(" ", uncertainMatches.Select(x => x.Reason).Distinct());
                uncertain.Add(new(line, "uncertain", cats, terms, reasons));
            }
            else if (line.Length >= 4 && !IsGenericSectionHeader(normalized))
            {
                clearLines.Add(line);
            }
        }

        return new(restricted, uncertain, clearLines);
    }

    // OCR sonrası dil seçicisini otomatik İngilizce / Türkçe tahmin eder (index: 0=TR, 1=EN, 2=FR, 3=DE)
    public static int GuessLanguageIndex(string? rawText)
    {
        if (string.IsNullOrWhiteSpace(rawText)) return 0;
        var norm = Normalize(rawText);
        // Türkçe karakterler varsa Türkçe öncelikli
        if (Regex.IsMatch(rawText, "[ğüşöçıİĞÜŞÖÇ]")) return 0;

        int Score(string words) => Regex.Matches(norm, $@"(?<![\p{{L}}])(?:{words})(?![\p{{L}}])", RegexOptions.CultureInvariant).Count;
        var enScore = Score("pork|bacon|ham|beef|chicken|salad|soup|sauce|grilled|fried|cheese|menu|starters|mains|desserts|drinks|ingredients|sugar|wheat|milk|wine|beer|burger|steak|served|with|and|the");
        var frScore = Score("porc|poulet|boeuf|salade|soupe|fromage|entrees|plats|desserts|avec|sans|vin");
        var deScore = Score("schwein|huhn|rind|salat|suppe|kase|zutaten|zucker|milch|wein|bier|mit|und");
        var trScore = Score("icindekiler|seker|sut|tavuk|dana|kofte|corba|salata|tatli|menu|domuz|sarap|veya");

        if (enScore >= 2 && enScore > trScore && enScore >= frScore && enScore >= deScore) return 1;
        if (frScore >= 2 && frScore > trScore && frScore > enScore) return 2;
        if (deScore >= 2 && deScore > trScore && deScore > enScore) return 3;
        return 0;
    }

    private static bool IsFalsePositiveOrNegated(string normalized, Match m)
    {
        var before = normalized[..m.Index];
        var after = normalized[(m.Index + m.Length)..];

        // "sugar alcohol", "chocolate liquor", "ginger ale", "root beer" istisnaları
        if (m.Value is "alcohol" or "alcoholic" && Regex.IsMatch(before, @"\b(?:sugar|non-?)\s*$")) return true;
        if (m.Value == "ale" && Regex.IsMatch(before, @"\bginger\s*$")) return true;
        if (m.Value == "beer" && Regex.IsMatch(before, @"\b(?:root|ginger|non-?alcoholic)\s*$")) return true;
        if (m.Value == "wine" && Regex.IsMatch(before, @"\b(?:non-?alcoholic|alcohol-?free)\s*$")) return true;
        if (m.Value == "rum" && Regex.IsMatch(after, @"^\s*flavor(?:ing)?\s*free")) return true;

        // Olumsuzlama ("no pork", "without pork", "pork-free", "domuz içermez", "alkolsüz", "alcohol-free")
        if (Regex.IsMatch(before, @"(?:^|[\s:(/,])(?:no|without|non-?|sans|ohne|kein|keine|halal)\s+$")) return true;
        if (Regex.IsMatch(after, @"^\s*(?:-?free|icermez|yok|suz|siz|frei)(?!\p{L})")) return true;
        return false;
    }

    private static bool IsGenericSectionHeader(string normalized) =>
        normalized is "menu" or "starters" or "appetizers" or "mains" or "main course" or "main courses"
            or "desserts" or "drinks" or "beverages" or "sides" or "salads" or "soups" or "specials"
            or "baslangiclar" or "ana yemekler" or "tatlilar" or "icecekler";

    public static string Normalize(string text)
    {
        var sb = new StringBuilder(text.Length);
        foreach (var c in text.ToLowerInvariant().Replace('ı', 'i').Replace('İ', 'i').Replace("œ", "oe").Replace("ß", "ss").Normalize(NormalizationForm.FormD))
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) sb.Append(c);
        return sb.ToString().Normalize(NormalizationForm.FormC).ToLowerInvariant();
    }
}

public static class MenuQuestions
{
    public static string Prepare(string text, string language)
    {
        if (string.IsNullOrWhiteSpace(text)) return "Önce menü metnini gir.";
        if (text.Length > 12000) return "Menü en fazla 12.000 karakter olabilir.";
        if (language == "tr") text = text.ToLower(CultureInfo.GetCultureInfo("tr-TR"));
        var questions = new List<string>
        {
            "• Bu yemeklerin tam içerik listesini paylaşabilir misiniz?",
            "• Sos, aroma ve katkı maddelerinin içerikleri nedir?",
            "• Aynı tava, ızgara veya kızartma yağında domuz ürünü pişiriliyor mu?"
        };
        var analysis = MenuAnalyzer.Analyze(text);
        if (analysis.Restricted.Count > 0)
            questions.Insert(0, "• Menüde domuz veya alkol içeren yemekler var: domuz ve alkol içermeyen, ayrı ekipmanda hazırlanan helal seçenekler hangileri?");
        string[] meat = language switch
        {
            "tr" => ["et", "tavuk", "köfte", "kebap", "domuz"],
            "en" => ["meat", "chicken", "beef", "pork", "lamb", "bacon", "ham", "steak", "burger"],
            "fr" => ["viande", "poulet", "boeuf", "bœuf", "porc", "agneau"],
            "de" => ["fleisch", "hähnchen", "huhn", "rind", "schwein", "lamm"],
            _ => []
        };
        if (Has(text, meat) || analysis.Uncertain.Count > 0)
            questions.Add("• Etin tedarikçisi ve varsa helal sertifikasının kapsamı nedir?");
        if (Has(text, ["çorba", "pilav", "sos", "soup", "broth", "sauce", "soupe", "bouillon", "suppe", "brühe"]))
            questions.Add("• Et suyu, bulyon veya hazır karışım kullanılıyor mu; kaynağı nedir?");
        if (Has(text, ["tatlı", "jelatin", "pasta", "dessert", "gelatin", "cake", "gâteau", "kuchen", "tiramisu"]))
            questions.Add("• Jelatin, alkol veya benzeri bileşenler var mı; varsa kaynakları nedir?");
        if (Has(text, ["şarap", "alkol", "bira", "wine", "beer", "alcohol", "rum", "vodka", "vin", "alcool", "wein", "alkohol"]))
            questions.Add("• Tarif veya soslarda şarap/alkol kullanılıyor mu; alkolsüz alternatif hazırlanabilir mi?");
        questions.Add("• İçeriği belirsiz bileşen çıkarılabilir mi veya içeriği açık başka bir yemek seçebilir miyim?");
        var coverage = "Analiz TR/EN/FR/DE/IT/ES menü anahtar kelimelerine dayanır; işletmenin yanıtı olmadan kesin helal onayı verilmez.";
        return string.Join("\n\n", questions) + "\n\n" + coverage;
    }
    private static bool Has(string text, string[] words) => words.Any(word =>
        Regex.IsMatch(text, @"(?<!\p{L})" +
            Regex.Escape(word) + @"(?!\p{L})",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant));
}
