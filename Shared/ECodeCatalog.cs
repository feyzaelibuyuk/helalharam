using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace HelalRehber.Shared;

// ============================================================================
// Ortak Katman (Shared): E-Kod Sözlüğü
// Hem Web (BlazorApp1) hem Mobil (helalharam MAUI) projesi aynı dosyayı paylaşır (DRY prensibi).
// 24 temel gıda katkı maddesinin (E120, E441, E471, E422, E920 vb.) kökeni, risk seviyesi ve kaynakları.
// ============================================================================
public sealed record ECodeEntry(
    string Code,
    string Name,
    string AltNames,
    string Category,
    string RiskLevel,
    string OriginSummary,
    string HalalNote,
    string CommonProducts,
    string SourceTitle,
    string SourceUrl);

public static class ECodeCatalog
{
    public const string RiskRestricted = "restricted";
    public const string RiskUncertain = "uncertain";
    public const string RiskLow = "low_risk";

    private const string Dhce = "https://halalcertification.ie/certification-requirements/";
    private const string Ifanca = "https://ifancahalal.pk/faqs/?include_category=general-halal";
    private const string Efsa = "https://www.efsa.europa.eu/en/topics/topic/food-additives";

    public static IReadOnlyList<ECodeEntry> All { get; } =
    [
        new(
            "E120",
            "Karmin / Koşnil (Karminik asit)",
            "Carmine, Cochineal, Carminic acid, Cochenille, Karminsäure",
            "Renklendirici",
            RiskRestricted,
            "Dactylopius coccus adlı kabuklu böceğin kurutulup işlenmesiyle elde edilen kırmızı boyadır.",
            "Böcek kaynaklıdır; DHCE, IFANCA ve yaygın helal standartlarında kısıtlı/kaçınılan katkı olarak değerlendirilir.",
            "Çilekli süt ve yoğurt, kırmızı şekerlemeler, meyveli içecekler, pastacılık sosları, salam/sosis renklendirmeleri.",
            "DHCE — yasaklı hayvansal ve böcek kaynakları",
            Dhce),
        new(
            "E441",
            "Jelatin",
            "Gelatin, Gelatine, Sığır jelatini, Domuz jelatini",
            "Jelleştirici / Kıvam artırıcı",
            RiskUncertain,
            "Genellikle sığır veya domuz deri ve kemiklerinden, bazen de balıktan elde edilen hayvansal proteindir.",
            "Domuz kaynaklıysa haramdır; sığır kaynaklıysa helal kesim ve sertifika teyidi gerekir. Kaynağı yazılmadıkça şüpheli kabul edilir.",
            "Yumuşak şekerler (jelibon), marşmelov, bazı yoğurt ve sütlü tatlılar, kapsüller, pastacılık jöleleri.",
            "DHCE — belirsiz kaynaklı hayvansal içerikler",
            Dhce),
        new(
            "E471",
            "Yağ asitlerinin mono ve digliseritleri",
            "Mono- and diglycerides of fatty acids, Mono ve digliseritler",
            "Emülgatör",
            RiskUncertain,
            "Bitkisel yağlardan (palm, soya, ayçiçeği) veya hayvansal yağlardan (domuz/sığır) üretilebilir.",
            "Etikette açıkça 'bitkisel kaynaklı' beyanı yoksa hayvansal köken riski nedeniyle kaynak kontrolü gerektirir.",
            "Ekmek ve unlu mamuller, kek, bisküvi, dondurma, margarin, çikolata, krem şanti.",
            "IFANCA — mono/digliserit kaynakları",
            Ifanca),
        new(
            "E472a",
            "Mono ve digliseritlerin asetik asit esterleri",
            "Acetic acid esters of mono- and diglycerides, ACETEM",
            "Emülgatör",
            RiskUncertain,
            "E471 türevidir; yağ asidi kısmı bitkisel veya hayvansal kaynaklı olabilir.",
            "Yağ asidi ve gliserol kaynağı belirtilmedikçe şüpheli kabul edilir; üreticiden bitkisel kaynak teyidi istenmelidir.",
            "Krem şanti, kek karışımları, kaplama çikolataları, dondurulmuş tatlılar.",
            "IFANCA — mono/digliserit esterleri",
            Ifanca),
        new(
            "E472b",
            "Mono ve digliseritlerin laktik asit esterleri",
            "Lactic acid esters of mono- and diglycerides, LACTEM",
            "Emülgatör",
            RiskUncertain,
            "E471 türevidir; yağ asidi kaynağı bitkisel veya hayvansal olabilir.",
            "Bitkisel kaynak beyanı yoksa şüpheli kabul edilir; özellikle ithal pastacılık ürünlerinde üreticiye sorulmalıdır.",
            "Pastacılık kremaları, köpürtülmüş tatlılar, kek ve bisküviler.",
            "IFANCA — mono/digliserit esterleri",
            Ifanca),
        new(
            "E472c",
            "Mono ve digliseritlerin sitrik asit esterleri",
            "Citric acid esters of mono- and diglycerides, CITREM",
            "Emülgatör",
            RiskUncertain,
            "E471 türevidir; yağ asidi kaynağı bitkisel veya hayvansal olabilir.",
            "Kaynak belirtilmeden kesin sınıflandırılmaz; bitkisel kaynak teyidi gerekir.",
            "Margarin, et ürünleri, bebek mamaları, soslar.",
            "IFANCA — mono/digliserit esterleri",
            Ifanca),
        new(
            "E472e",
            "Mono ve digliseritlerin diasetil tartarik asit esterleri",
            "DATEM, Diacetyl tartaric acid esters of mono- and diglycerides",
            "Emülgatör",
            RiskUncertain,
            "Fırıncılıkta çok yaygın kullanılan E471 türevidir; bitkisel veya hayvansal yağlardan üretilebilir.",
            "Etikette bitkisel kaynak belirtilmemişse şüpheli kabul edilir ve üreticiden kaynak bilgisi sorulmalıdır.",
            "Paketli ekmek, hamburger/tost ekmeği, poğaça, kraker, dondurulmuş hamur işleri.",
            "IFANCA — mono/digliserit esterleri",
            Ifanca),
        new(
            "E322",
            "Lesitin",
            "Lecithin, Soya lesitini, Ayçiçeği lesitini, Yumurta lesitini",
            "Emülgatör",
            RiskUncertain,
            "Çoğunlukla soya veya ayçiçeğinden, bazen yumurta sarısından veya nadiren hayvansal dokulardan elde edilir.",
            "Etikette 'soya lesitini' veya 'ayçiçeği/bitkisel lesitin' yazıyorsa hayvansal belirsizlik azalır; kaynak yazmıyorsa kontrol edilmelidir.",
            "Çikolata, gofret, bisküvi, margarin, hazır kekler.",
            "IFANCA — lesitin kaynakları",
            Ifanca),
        new(
            "E422",
            "Gliserol (Gliserin)",
            "Glycerol, Glycerin, Glycerine, Glyzerin",
            "Nem tutucu / Çözücü",
            RiskUncertain,
            "Bitkisel yağlardan, sentetik petrokimyasal yoldan veya hayvansal yağlardan üretilebilir.",
            "Kaynak etikette belirtilmedikçe şüpheli kabul edilir; 'bitkisel gliserin' beyanı belirsizliği azaltır ancak sertifika değildir.",
            "Yumuşak kekler, şeker hamuru, aroma taşıyıcıları, sakız, kuru meyve kaplamaları.",
            "IFANCA — gliserin kaynakları",
            Ifanca),
        new(
            "E476",
            "Poligliserol polirisinoleat (PGPR)",
            "Polyglycerol polyricinoleate, PGPR",
            "Emülgatör",
            RiskUncertain,
            "Hint yağı asitleri ve poligliserolden üretilir; gliserol kısmı bitkisel veya hayvansal olabilir.",
            "Çoğunlukla bitkisel üretilse de gliserol kaynağı etikette yazmıyorsa üreticiden teyit edilmelidir.",
            "Çikolata, kokolin kaplamalar, sürülebilir çikolata kremaları.",
            "IFANCA — emülgatör kaynakları",
            Ifanca),
        new(
            "E481",
            "Sodyum stearoil-2-laktilat (SSL)",
            "Sodium stearoyl-2-lactylate, SSL",
            "Emülgatör",
            RiskUncertain,
            "Stearik asit ve laktik asitten üretilir; stearik asit bitkisel veya hayvansal yağ kaynaklı olabilir.",
            "Stearik asidin kaynağı belirtilmeden kesin uygunluk verilemez; şüpheli olarak incelenmelidir.",
            "Tost/sandviç ekmekleri, unlu mamuller, kahve beyazlatıcıları.",
            "IFANCA — stearat kaynakları",
            Ifanca),
        new(
            "E542",
            "Yenilebilir kemik fosfatı",
            "Edible bone phosphate, Kemik fosfatı, Knochenphosphat",
            "Topaklanmayı önleyici / Mineral",
            RiskUncertain,
            "Hayvan kemiklerinden elde edilen kalsiyum fosfat bileşiğidir.",
            "Doğrudan hayvansal kemik kökenlidir; hangi hayvandan ve nasıl kesimle elde edildiği doğrulanmadan tüketilmesi risklidir.",
            "Bazı takviye edici gıdalar, toz karışımlar (AB'de gıdada kullanımı sınırlıdır).",
            "DHCE — hayvansal kaynaklı katkılar",
            Dhce),
        new(
            "E627",
            "Disodyum guanilat",
            "Disodium guanylate, Ribonükleotid",
            "Lezzet artırıcı",
            RiskUncertain,
            "Maya özütü/fermantasyon yoluyla üretilebildiği gibi balık veya et kaynaklarından da elde edilebilir.",
            "Üretim kaynağı (bitkisel/mikrobiyal mi hayvansal mı) etikette yer almadıkça şüpheli olarak değerlendirilir.",
            "Cips, hazır çorba, bulyon, noodle sosları, çeşniler.",
            "IFANCA — lezzet artırıcılar",
            Ifanca),
        new(
            "E631",
            "Disodyum inosinat",
            "Disodium inosinate, İnosinat",
            "Lezzet artırıcı",
            RiskUncertain,
            "Tapyoka nişastası fermantasyonuyla üretilebildiği gibi domuz/sığır eti veya balık kaynaklı olabilir.",
            "Özellikle ithal cips ve hazır noodle ürünlerinde hayvansal kaynak olasılığı nedeniyle üretici teyidi gerektirir.",
            "Aromalı cipsler, hazır noodle, bulyon, hazır sos ve çorbalar.",
            "IFANCA — lezzet artırıcılar",
            Ifanca),
        new(
            "E635",
            "Disodyum 5'-ribonükleotidler",
            "Disodium 5'-ribonucleotides, E627 + E631 karışımı",
            "Lezzet artırıcı",
            RiskUncertain,
            "E627 ve E631 karışımıdır; mikrobiyal fermantasyon veya hayvansal/balık kaynaklı olabilir.",
            "Kaynak beyanı olmadan kesin sınıflandırılmaz; özellikle ithal atıştırmalıklarda kontrol edilmelidir.",
            "Cips, kraker çeşnileri, hazır çorba, sos ve et bulyonları.",
            "IFANCA — lezzet artırıcılar",
            Ifanca),
        new(
            "E904",
            "Şellak",
            "Shellac, Schellack, Gomme-laque",
            "Parlatıcı / Kaplama maddesi",
            RiskUncertain,
            "Kerria lacca böceğinin reçineli salgısından elde edilen parlatıcıdır; işlenirken etanol çözücü kullanılabilir.",
            "Böcek salgısı kökeni ve çözücü alkol kullanımı nedeniyle helal standartları arasında hassasiyet/ihtilaf konusudur.",
            "Parlak draje şekerlemeler, çikolata kaplı yemişler, bazı meyve kaplamaları, tablet kaplamalar.",
            "DHCE — parlatıcılar ve böcek kaynakları",
            Dhce),
        new(
            "E920",
            "L-Sistein",
            "L-Cysteine, L-Sistein hidroklorür",
            "Un işlem maddesi",
            RiskUncertain,
            "Hayvansal tüy/kıl/boynuz, sentetik/mikrobiyal fermantasyon veya (bazı ülkelerde kısıtlı) insan saçından elde edilebilir.",
            "Fermantasyon/bitkisel kaynak beyanı yoksa yüksek hassasiyetli şüpheli katkı olarak incelenmelidir.",
            "Bazı endüstriyel ekmekler, pizza/hamburger hamurları, unlu mamuller.",
            "IFANCA — L-sistein kaynakları",
            Ifanca),
        new(
            "E921",
            "L-Sistin",
            "L-Cystine, L-Sistin",
            "Un işlem maddesi",
            RiskUncertain,
            "L-sisteinin oksitlenmiş formudur; benzer şekilde hayvansal tüy/kıl veya fermantasyon kaynaklı olabilir.",
            "Kaynak beyanı olmadan kesin sınıflandırılmaz; mikrobiyal/bitkisel üretim teyidi aranır.",
            "Bazı fırıncılık hamur geliştiricileri ve takviyeler.",
            "IFANCA — aminoasit kaynakları",
            Ifanca),
        new(
            "E1510",
            "Etanol (Etil alkol)",
            "Ethanol, Ethyl alcohol, Etil alkol, Alcool éthylique",
            "Çözücü / Taşıyıcı",
            RiskRestricted,
            "Fermantasyon veya sentetik yolla elde edilen etil alkoldür; aroma çözücüsü veya koruyucu olarak kullanılabilir.",
            "Alkol kökeni, üretim yöntemi ve son üründeki kalıntı miktarı nedeniyle bu profilde yüksek hassasiyetle kısıtlı/kontrol gerektiren madde olarak işaretlenir.",
            "Bazı sıvı aromalar, paketli kek koruyucuları, soslar ve tatlılar.",
            "DHCE — alkol ve çözücüler",
            Dhce),
        new(
            "E100",
            "Kurkumin",
            "Curcumin, Zerdeçal özütü, Turmeric extract",
            "Renklendirici",
            RiskLow,
            "Zerdeçal (Curcuma longa) bitkisinin kökünden elde edilen doğal sarı renklendiricidir.",
            "Kökeni bitkiseldir; ancak ticari preparatlarda kullanılan çözücü/emülgatör (ör. polisorbat) ayrıca üreticiden teyit edilmelidir. Tek başına sertifika değildir.",
            "Hardal, köri sosları, dondurma, şekerlemeler, margarin.",
            "EFSA — gıda katkı maddeleri değerlendirmesi",
            Efsa),
        new(
            "E160a",
            "Karotenler (Beta-karoten)",
            "Carotenes, Beta-carotene, Beta karoten",
            "Renklendirici",
            RiskLow,
            "Havuç gibi bitkilerden, alglerden veya sentetik/fermantasyon yoluyla elde edilen sarı-turuncu pigmenttir.",
            "Ana madde bitkisel/sentetiktir; ancak kapsülleme ortamında nadiren jelatin taşıyıcı kullanılabileceğinden ürün bütünü ayrıca kontrol edilmelidir.",
            "Meyve suları, margarin, peynir, kek ve içecekler.",
            "EFSA — gıda katkı maddeleri değerlendirmesi",
            Efsa),
        new(
            "E300",
            "Askorbik asit (C vitamini)",
            "Ascorbic acid, Vitamin C, C vitamini",
            "Antioksidan",
            RiskLow,
            "Genellikle glikozdan fermantasyon ve kimyasal sentez yoluyla üretilen C vitaminidir.",
            "Yaygın olarak bitkisel/fermantasyon kökenli kabul edilir; yine de ürünün tamamı için helal sertifikası yerine geçmez.",
            "Meyve suları, ekmek unu, reçeller, içecekler.",
            "EFSA — gıda katkı maddeleri değerlendirmesi",
            Efsa),
        new(
            "E330",
            "Sitrik asit",
            "Citric acid, Limon tuzu",
            "Asitlik düzenleyici",
            RiskLow,
            "Narenciyede doğal bulunur; endüstride çoğunlukla şeker/nişasta fermantasyonuyla üretilir.",
            "Bitkisel/fermantasyon kökenli yaygın bir asitlik düzenleyicidir; tek başına ürün helal onayı anlamına gelmez.",
            "Gazlı ve meyveli içecekler, reçeller, şekerlemeler, soslar.",
            "EFSA — gıda katkı maddeleri değerlendirmesi",
            Efsa),
        new(
            "E440",
            "Pektin",
            "Pectin, Elma pektini, Narenciye pektini",
            "Jelleştirici / Kıvam artırıcı",
            RiskLow,
            "Elma posası ve narenciye kabuklarından elde edilen bitkisel jelleştiricidir.",
            "Bitkisel kaynaklıdır (jelatine yaygın bitkisel alternatiftir); ancak son ürünün diğer bileşenleri ayrıca incelenmelidir.",
            "Reçel, marmelat, meyveli yoğurt, bitkisel jöleli şekerlemeler.",
            "EFSA — gıda katkı maddeleri değerlendirmesi",
            Efsa)
    ];

    public static IReadOnlyList<ECodeEntry> Search(string? query, string? riskFilter = null)
    {
        var risk = NormalizeRisk(riskFilter);
        var term = Normalize(query);
        var compactTerm = term.Replace(" ", "").Replace("-", "");
        return All.Where(entry =>
        {
            if (risk.Length > 0 && entry.RiskLevel != risk) return false;
            if (term.Length == 0) return true;
            var codeNorm = Normalize(entry.Code);
            var numberPart = codeNorm.TrimStart('e');
            if (codeNorm.Contains(compactTerm, StringComparison.Ordinal) ||
                (compactTerm.Length >= 2 && numberPart.StartsWith(compactTerm, StringComparison.Ordinal)))
                return true;
            return Normalize(entry.Name).Contains(term, StringComparison.Ordinal) ||
                   Normalize(entry.AltNames).Contains(term, StringComparison.Ordinal) ||
                   Normalize(entry.Category).Contains(term, StringComparison.Ordinal) ||
                   Normalize(entry.CommonProducts).Contains(term, StringComparison.Ordinal);
        }).ToList();
    }

    public static ECodeEntry? FindByCode(string? code)
    {
        var compact = Normalize(code).Replace(" ", "").Replace("-", "");
        if (compact.Length == 0) return null;
        if (!compact.StartsWith('e') && char.IsDigit(compact[0])) compact = "e" + compact;
        return All.FirstOrDefault(x => Normalize(x.Code) == compact);
    }

    public static IReadOnlyList<ECodeEntry> ExtractMentionedCodes(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return [];
        var found = new List<ECodeEntry>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (Match match in Regex.Matches(text, @"(?<![\p{L}\p{N}])e[\s-]?(\d{3,4}[a-f]?)(?![\p{L}\p{N}])", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant))
        {
            var entry = FindByCode("E" + match.Groups[1].Value);
            if (entry is not null && seen.Add(entry.Code))
                found.Add(entry);
        }
        return found;
    }

    public static string NormalizeRisk(string? risk) => (risk ?? "").Trim().ToLowerInvariant() switch
    {
        RiskRestricted => RiskRestricted,
        RiskUncertain => RiskUncertain,
        RiskLow => RiskLow,
        _ => ""
    };

    private static string Normalize(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return "";
        var result = new StringBuilder(value.Length);
        foreach (var c in value.Trim().Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                result.Append(c == 'ı' ? 'i' : char.ToLowerInvariant(c));
        }
        return result.ToString().Normalize(NormalizationForm.FormC);
    }
}
