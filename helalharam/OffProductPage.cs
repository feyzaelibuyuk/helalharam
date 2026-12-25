using System.Net.Http.Json;
using HelalRehber.Shared;
using Microsoft.Maui.Controls.Shapes;

namespace helalharam;

// ============================================================================
// Mobil Ürün Analiz Ekranı (Open Food Facts Barkod Sonucu)
// - OOP Kalıtım (Inheritance): MAUI ContentPage sınıfından miras alır.
// - OOP Kapsülleme: HttpClient, barkod ve yükleme durumu private alanlarda tutulur.
// - Backend'deki /api/off/products/{barcode} uç noktasını çağırır; dönen JSON verisini
//   renkli risk kartı, kişisel alerjen uyarısı, E-kod rozetleri ve sertifika özeti olarak çizer.
// ============================================================================
public sealed class OffProductPage : ContentPage
{
    private readonly HttpClient client;
    private readonly string barcode;
    private readonly VerticalStackLayout body = new() { Padding = new Thickness(18, 16, 18, 28), Spacing = 14 };
    private bool loading;

    public OffProductPage(string code, HttpClient httpClient)
    {
        barcode = code;
        client = httpClient;
        Title = Ui.T("productDetails");
        BackgroundColor = Color.FromArgb("#F7F9F8");
        FlowDirection = Ui.Direction;
        Content = new ScrollView { Content = body };
        ToolbarItems.Add(new ToolbarItem(Ui.T("close"), null, async () =>
        {
            if (Navigation.NavigationStack.Count > 1) await Navigation.PopAsync();
            else await Navigation.PopModalAsync();
        }));
    }

    // OOP Polimorfizm (Override): Sayfa ekrana geldiğinde veriyi otomatik olarak API'den çeker.
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (!loading) await LoadAsync();
    }

    private static Border Card(View content, string bg = "#FFFFFF", string stroke = "#E5ECE8", double strokeThickness = 1) => new()
    {
        Content = content,
        Padding = 15,
        BackgroundColor = Color.FromArgb(bg),
        Stroke = Color.FromArgb(stroke),
        StrokeThickness = strokeThickness,
        StrokeShape = new RoundRectangle { CornerRadius = 16 }
    };

    private async Task LoadAsync()
    {
        loading = true;
        body.Clear();
        body.Add(Card(new Label { Text = Ui.T("offLoading"), FontSize = 15, TextColor = Color.FromArgb("#6B7B74") }));
        try
        {
            // Backend REST API'ye HTTP GET isteği gönderilir ve JSON cevabı C# nesnesine dönüştürülür.
            using var response = await client.GetAsync($"api/off/products/{Uri.EscapeDataString(barcode)}");
            var result = await response.Content.ReadFromJsonAsync<Result>();
            body.Clear();
            if (result?.Product is not { } p)
            {
                var notFound = new VerticalStackLayout { Spacing = 10 };
                notFound.Add(new Label { Text = "⚠ " + (result?.Message ?? "Ürün bilgisi alınamadı."), FontSize = 15, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#B5720C") });
                body.Add(Card(notFound, "#FDF6DF", "#EAD89B", 1.2));
                ReadLabel();
                if (response.StatusCode is System.Net.HttpStatusCode.BadGateway or System.Net.HttpStatusCode.TooManyRequests) Retry();
                return;
            }

            // 1. Product Header Card (matches Paketli Gıda Sonucu mockup)
            var headerContent = new VerticalStackLayout { Spacing = 12 };
            var headerRow = new Grid { ColumnDefinitions = [new ColumnDefinition(new GridLength(56)), new ColumnDefinition(GridLength.Star)], ColumnSpacing = 12 };
            if (Uri.TryCreate(p.ImageUrl, UriKind.Absolute, out var image) && image.Scheme == "https" && image.Host == "images.openfoodfacts.org")
            {
                headerRow.Add(new Border
                {
                    WidthRequest = 56,
                    HeightRequest = 56,
                    Stroke = Color.FromArgb("#E5ECE8"),
                    BackgroundColor = Colors.White,
                    StrokeShape = new RoundRectangle { CornerRadius = 14 },
                    Content = new Image { Source = ImageSource.FromUri(image), WidthRequest = 56, HeightRequest = 56, Aspect = Aspect.AspectFit }
                }, 0, 0);
            }
            else
            {
                headerRow.Add(new Border
                {
                    WidthRequest = 56,
                    HeightRequest = 56,
                    StrokeThickness = 0,
                    BackgroundColor = Color.FromArgb("#EEF3F0"),
                    StrokeShape = new RoundRectangle { CornerRadius = 14 },
                    Content = new Label { Text = "📦", FontSize = 24, HorizontalTextAlignment = TextAlignment.Center, VerticalTextAlignment = TextAlignment.Center }
                }, 0, 0);
            }

            var titles = new VerticalStackLayout { Spacing = 3 };
            titles.Add(new Label { Text = "OPEN FOOD FACTS", FontSize = 10, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#6B7B74") });
            titles.Add(new Label { Text = p.Name, FontSize = 19, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#18241F") });
            titles.Add(new Label { Text = $"{p.Brand} • {Ui.T("barcode")}: {p.Barcode}", FontSize = 12, TextColor = Color.FromArgb("#6B7B74") });
            headerRow.Add(titles, 1, 0);
            headerContent.Add(headerRow);
            headerContent.Add(DeviceFavorites.Button(this, new FavoriteItem("off", p.Barcode, p.Name, p.Brand)));
            body.Add(Card(headerContent));

            // 2. Hero Status Banner (Red / Yellow / Green + Icon + Text)
            var (bannerBg, bannerStroke, bannerFg, iconBg, symbol) = AssessmentVisual(p.Assessment);
            var bannerGrid = new Grid { ColumnDefinitions = [new ColumnDefinition(new GridLength(38)), new ColumnDefinition(GridLength.Star)], ColumnSpacing = 12 };
            bannerGrid.Add(new Border
            {
                WidthRequest = 38,
                HeightRequest = 38,
                StrokeThickness = 0,
                BackgroundColor = Color.FromArgb(iconBg),
                StrokeShape = new RoundRectangle { CornerRadius = 19 },
                VerticalOptions = LayoutOptions.Start,
                Content = new Label { Text = symbol, FontSize = 18, FontAttributes = FontAttributes.Bold, TextColor = Colors.White, HorizontalTextAlignment = TextAlignment.Center, VerticalTextAlignment = TextAlignment.Center }
            }, 0, 0);

            var bannerInfo = new VerticalStackLayout { Spacing = 6 };
            bannerInfo.Add(new Label { Text = p.Assessment.ToUpperInvariant(), FontSize = 14, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb(bannerFg) });
            bannerInfo.Add(new Label { Text = p.AssessmentNote, FontSize = 13, TextColor = Color.FromArgb("#2C3B34") });
            bannerInfo.Add(new Border
            {
                Padding = new Thickness(10, 5),
                BackgroundColor = Color.FromArgb("#FFFFFFCC"),
                StrokeThickness = 0,
                HorizontalOptions = LayoutOptions.Start,
                StrokeShape = new RoundRectangle { CornerRadius = 8 },
                Content = new Label { Text = "Kaynak: Open Food Facts" + (result.FromCache ? " (önbellekten)" : ""), FontSize = 11, TextColor = Color.FromArgb("#4B5C54") }
            });
            bannerGrid.Add(bannerInfo, 1, 0);
            body.Add(Card(bannerGrid, bannerBg, bannerStroke, 1.2));

            // 3. Prominent Personal Allergen / Diet Alert Panel
            await DeviceFoodPreferences.AppendAsync(this, body, p.Ingredients, p.IngredientsLanguage, p.Allergens, p.Traces);

            // 4. 2-Column Compact Summary Cards (Kaynak Alerjen Etiketleri | Sertifika Bilgisi)
            var twoCol = new Grid { ColumnDefinitions = [new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Star)], ColumnSpacing = 10 };
            var leftCard = new VerticalStackLayout { Spacing = 4 };
            leftCard.Add(new Label { Text = "Kaynak Alerjenleri", FontSize = 12, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#5E7168") });
            leftCard.Add(new Label { Text = $"Alerjen: {Join(p.Allergens)}", FontSize = 12, TextColor = Color.FromArgb("#18241F") });
            leftCard.Add(new Label { Text = $"Eser: {Join(p.Traces)}", FontSize = 11, TextColor = Color.FromArgb("#6B7B74") });
            twoCol.Add(Card(leftCard), 0, 0);

            var rightCard = new VerticalStackLayout { Spacing = 4 };
            rightCard.Add(new Label { Text = "Sertifika Bilgisi", FontSize = 12, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#5E7168") });
            var hasCert = p.Certificate is { Number.Length: > 0 };
            rightCard.Add(new Label
            {
                Text = hasCert ? $"✓ {p.Certificate!.Issuer} ({p.Certificate.Number})" : "✕ " + (p.Certificate?.Message ?? "Resmî sertifika kaydı yok"),
                FontSize = 12,
                FontAttributes = FontAttributes.Bold,
                TextColor = Color.FromArgb(hasCert ? "#0F8A43" : "#4B5C54")
            });
            twoCol.Add(Card(rightCard), 1, 0);
            body.Add(twoCol);

            // 5. Rule Findings (if any)
            if (p.IngredientAssessment is { Findings.Count: > 0 } evaluation)
            {
                var findStack = new VerticalStackLayout { Spacing = 10 };
                findStack.Add(new Label { Text = $"İÇERİK BULGULARI ({evaluation.Findings.Count})", FontSize = 12, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#5E7168") });
                foreach (var finding in evaluation.Findings)
                {
                    var fStack = new VerticalStackLayout { Spacing = 4 };
                    fStack.Add(new Label { Text = finding.Ingredient, FontSize = 15, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#18241F") });
                    fStack.Add(new Label { Text = $"Etikette eşleşen: {finding.MatchedText}", FontSize = 12, TextColor = Color.FromArgb("#5E7168") });
                    fStack.Add(new Label { Text = finding.Reason, FontSize = 13, TextColor = Color.FromArgb("#2C3B34") });
                    if (Uri.TryCreate(finding.SourceUrl, UriKind.Absolute, out var uri))
                    {
                        var refBtn = new Button { Text = finding.SourceTitle + " ↗", BackgroundColor = Color.FromArgb("#EFF5F1"), TextColor = Color.FromArgb("#0F8A43"), FontSize = 12, CornerRadius = 10 };
                        refBtn.Clicked += async (_, _) =>
                        {
                            try { await Launcher.Default.OpenAsync(uri); }
                            catch (Exception ex) when (ex is InvalidOperationException or FeatureNotSupportedException) { await DisplayAlertAsync("Kaynak", "Bağlantı açılamadı.", "Tamam"); }
                        };
                        fStack.Add(refBtn);
                    }
                    findStack.Add(Card(fStack, "#F9FBFA"));
                }
                findStack.Add(new Label { Text = $"{evaluation.Profile} · {evaluation.RuleVersion}", FontSize = 11, TextColor = Color.FromArgb("#6B7B74") });
                body.Add(Card(findStack));
            }

            // 6. Full Ingredients + E-Codes + Translation or OCR Fallback
            var ingStack = new VerticalStackLayout { Spacing = 10 };
            ingStack.Add(new Label { Text = "≡ " + Ui.T("productIngredientsAccordion"), FontSize = 15, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#18241F") });
            if (string.IsNullOrWhiteSpace(p.Ingredients))
            {
                ingStack.Add(new Label { Text = "Ürün bulundu; kaynakta içindekiler metni yok. Ambalajdaki etiketi fotoğrafla okuyabilir veya metni elle girebilirsin.", FontSize = 13, TextColor = Color.FromArgb("#B5720C") });
                body.Add(Card(ingStack));
                ReadLabel();
            }
            else
            {
                ingStack.Add(new Border
                {
                    Padding = 12,
                    BackgroundColor = Color.FromArgb("#F5F7F6"),
                    Stroke = Color.FromArgb("#E5ECE8"),
                    StrokeThickness = 1,
                    StrokeShape = new RoundRectangle { CornerRadius = 10 },
                    Content = new Label { Text = p.Ingredients, FontSize = 13, TextColor = Color.FromArgb("#18241F") }
                });
                var mentioned = ECodeCatalog.ExtractMentionedCodes(p.Ingredients);
                if (mentioned.Count > 0)
                {
                    var wrap = new FlexLayout { Wrap = Microsoft.Maui.Layouts.FlexWrap.Wrap };
                    foreach (var ec in mentioned)
                    {
                        var (cBg, cFg) = ec.RiskLevel switch
                        {
                            ECodeCatalog.RiskRestricted => ("#FDECEC", "#B91C1C"),
                            ECodeCatalog.RiskLow => ("#E8F7EE", "#0F8A43"),
                            _ => ("#FDF6DF", "#B5720C")
                        };
                        var key = ec.Code;
                        var chip = new Button { Text = $"{ec.Code} · {ec.Name}", BackgroundColor = Color.FromArgb(cBg), TextColor = Color.FromArgb(cFg), FontSize = 11, FontAttributes = FontAttributes.Bold, CornerRadius = 14, Padding = new Thickness(10, 5), Margin = new Thickness(0, 0, 6, 6) };
                        chip.Clicked += async (_, _) => await Navigation.PushModalAsync(new NavigationPage(new ECodeGlossaryPage(key)));
                        wrap.Add(chip);
                    }
                    ingStack.Add(wrap);
                }
                var translate = new Button { Text = "🌐 İçindekilerin tamamını çevir →", BackgroundColor = Color.FromArgb("#0EA84B"), TextColor = Colors.White, FontAttributes = FontAttributes.Bold, FontSize = 13, CornerRadius = 10 };
                translate.Clicked += async (_, _) => await Navigation.PushAsync(new TranslationPage(p.Ingredients, p.IngredientsLanguage));
                ingStack.Add(translate);
                body.Add(Card(ingStack));
            }

            // 7. Certificate Details & Source Metadata
            var metaStack = new VerticalStackLayout { Spacing = 6 };
            metaStack.Add(new Label { Text = "Kaynak ve Sertifika Ayrıntıları", FontSize = 14, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#18241F") });
            if (p.Certificate is { Number.Length: > 0 } cert)
            {
                metaStack.Add(new Label { Text = $"Kurum: {cert.Issuer}\nBelge: {cert.Number}\nÜretim yeri: {cert.Factory}\nGeçerlilik: {cert.ValidFrom:dd.MM.yyyy} — {cert.ValidUntil:dd.MM.yyyy}\nKayıt kontrolü: {cert.CheckedOn:dd.MM.yyyy}", FontSize = 12, TextColor = Color.FromArgb("#2C3B34") });
                var certBtn = new Button { Text = "Resmî belge kaydını aç ↗", BackgroundColor = Color.FromArgb("#E8F7EE"), TextColor = Color.FromArgb("#0F8A43"), FontSize = 12, CornerRadius = 10 };
                certBtn.Clicked += async (_, _) =>
                {
                    try { await Launcher.Default.OpenAsync(new Uri(cert.VerificationUrl)); }
                    catch (Exception ex) when (ex is InvalidOperationException or FeatureNotSupportedException) { await DisplayAlertAsync("Belge", "Bağlantı açılamadı.", "Tamam"); }
                };
                metaStack.Add(certBtn);
            }
            metaStack.Add(new Label { Text = $"Dil: {p.IngredientsLanguage} · Ülkeler: {Join(p.Countries)}\nKategoriler: {Join(p.Categories)}\nEtiketler: {Join(p.Labels)}", FontSize = 12, TextColor = Color.FromArgb("#6B7B74") });
            metaStack.Add(new Label { Text = $"Kaynak güncellemesi: {p.SourceUpdatedUtc?.ToString("dd.MM.yyyy") ?? "Belirtilmedi"} · Alınma: {p.FetchedAtUtc:dd.MM.yyyy}", FontSize = 11, TextColor = Color.FromArgb("#7D8E86") });
            if (Uri.TryCreate(p.SourceUrl, UriKind.Absolute, out var source) && source.Scheme == "https" && source.Host == "world.openfoodfacts.org")
            {
                var srcBtn = new Button { Text = "Open Food Facts kaynağını aç ↗", BackgroundColor = Color.FromArgb("#F2F6F4"), TextColor = Color.FromArgb("#18241F"), FontSize = 12, CornerRadius = 10 };
                srcBtn.Clicked += async (_, _) =>
                {
                    try { await Launcher.Default.OpenAsync(source); }
                    catch (Exception ex) when (ex is InvalidOperationException or FeatureNotSupportedException) { await DisplayAlertAsync("Kaynak", "Bağlantı açılamadı.", "Tamam"); }
                };
                metaStack.Add(srcBtn);
            }
            body.Add(Card(metaStack));

            // 8. Bottom Outline Correction Button
            var correction = new Button
            {
                Text = "✎ Bilgi Düzelt veya Eksik Bildir",
                BackgroundColor = Colors.White,
                TextColor = Color.FromArgb("#3D4F47"),
                BorderColor = Color.FromArgb("#D8E2DC"),
                BorderWidth = 1,
                CornerRadius = 14,
                FontSize = 14,
                FontAttributes = FontAttributes.Bold,
                Padding = new Thickness(14, 12)
            };
            correction.Clicked += async (_, _) => await Navigation.PushAsync(new CorrectionPage("off", p.Barcode, p.Name, client));
            body.Add(correction);

            body.Add(new Label { Text = "Helal etiketi kontrol edilmiş sertifika değildir. Veri: Open Food Facts · ODbL.", FontSize = 11, TextColor = Color.FromArgb("#7D8E86"), HorizontalTextAlignment = TextAlignment.Center });
        }
        catch (Exception ex) when (ex is HttpRequestException or System.Net.WebException or IOException or TaskCanceledException or System.Text.Json.JsonException)
        {
            body.Clear();
            body.Add(Card(new Label { Text = "⚠ Sunucuya ulaşılamadı. Blazor/API projesinin çalıştığını kontrol edin.", FontSize = 14, TextColor = Color.FromArgb("#B91C1C") }, "#FDECEC", "#F3BDBD", 1.2));
            ReadLabel();
            Retry();
        }
        finally { loading = false; }
    }

    private void ReadLabel()
    {
        var read = new Button { Text = "📷 Etiket fotoğrafını oku veya içindekileri elle gir", BackgroundColor = Color.FromArgb("#0EA84B"), TextColor = Colors.White, FontAttributes = FontAttributes.Bold, CornerRadius = 12, Padding = new Thickness(14, 12) };
        read.Clicked += async (_, _) => await Navigation.PushAsync(new OcrPage(0));
        body.Add(read);
        body.Add(new Label { Text = "Fotoğraftan okuma ve elle giriş için devam edebilirsin. İçerik analizi ve çeviri için ilgili servislerin erişilebilir olması gerekir.", FontSize = 12, TextColor = Color.FromArgb("#6B7B74") });
    }

    private void Retry()
    {
        var retry = new Button { Text = "Tekrar dene", BackgroundColor = Colors.White, TextColor = Color.FromArgb("#18241F"), BorderColor = Color.FromArgb("#DFE7E2"), BorderWidth = 1, CornerRadius = 12 };
        retry.Clicked += async (_, _) => await LoadAsync();
        body.Add(retry);
    }

    private static (string Bg, string Stroke, string Fg, string IconBg, string Symbol) AssessmentVisual(string assessment)
    {
        var text = (assessment ?? "").ToLowerInvariant();
        if (text.Contains("uygun değil") || text.Contains("kısıtlı") || text.Contains("haram"))
            return ("#FDECEC", "#F3BDBD", "#B91C1C", "#D93838", "⛔");
        if (text.Contains("risk bulunmadı") || text == "uygun")
            return ("#E8F7EE", "#B7DFC7", "#0F8A43", "#0EA84B", "✓");
        return ("#FDF6DF", "#EAD89B", "#B5720C", "#E09124", "!");
    }

    private static string Join(string[] tags) => tags.Length == 0 ? "Belirtilmedi" : string.Join(", ", tags.Select(t => t.Contains(':') ? t[(t.IndexOf(':') + 1)..] : t));

    private sealed class Result
    {
        public Product? Product { get; set; }
        public string Message { get; set; } = "";
        public bool FromCache { get; set; }
    }
    private sealed class Evaluation
    {
        public string Profile { get; set; } = "";
        public string RuleVersion { get; set; } = "";
        public string Coverage { get; set; } = "";
        public List<Finding> Findings { get; set; } = [];
    }
    private sealed class Finding
    {
        public string Ingredient { get; set; } = "";
        public string MatchedText { get; set; } = "";
        public string Reason { get; set; } = "";
        public string SourceTitle { get; set; } = "";
        public string SourceUrl { get; set; } = "";
    }
    private sealed class Certificate
    {
        public string Message { get; set; } = "";
        public string Issuer { get; set; } = "";
        public string Number { get; set; } = "";
        public string Factory { get; set; } = "";
        public string VerificationUrl { get; set; } = "";
        public DateOnly? ValidFrom { get; set; }
        public DateOnly? ValidUntil { get; set; }
        public DateOnly? CheckedOn { get; set; }
    }
    private sealed class Product
    {
        public string Barcode { get; set; } = "";
        public string Name { get; set; } = "";
        public string Brand { get; set; } = "";
        public string Ingredients { get; set; } = "";
        public string IngredientsLanguage { get; set; } = "";
        public string[] Allergens { get; set; } = [];
        public string[] Traces { get; set; } = [];
        public string[] Countries { get; set; } = [];
        public string[] Categories { get; set; } = [];
        public string[] Labels { get; set; } = [];
        public string ImageUrl { get; set; } = "";
        public string SourceUrl { get; set; } = "";
        public DateTimeOffset FetchedAtUtc { get; set; }
        public DateTimeOffset? SourceUpdatedUtc { get; set; }
        public string Assessment { get; set; } = "";
        public string AssessmentNote { get; set; } = "";
        public Certificate? Certificate { get; set; }
        public Evaluation? IngredientAssessment { get; set; }
    }
}
