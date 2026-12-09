using System.Net.Http.Json;
using HelalRehber.Shared;
using Microsoft.Maui.Controls.Shapes;

namespace helalharam;

public sealed class ProductDetailsPage : ContentPage
{
    private readonly int productId;
    private readonly HttpClient client;
    private readonly VerticalStackLayout body = new() { Padding = new Thickness(18, 16, 18, 28), Spacing = 14 };
    private bool loading;

    public ProductDetailsPage(int id, HttpClient httpClient)
    {
        productId = id;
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
        body.Add(Card(new Label { Text = Ui.T("loadingProduct"), FontSize = 15, TextColor = Color.FromArgb("#6B7B74") }));
        try
        {
            using var response = await client.GetAsync($"api/products/{productId}");
            body.Clear();
            if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
            {
                body.Add(Card(new Label { Text = Ui.T("productNotFound"), FontSize = 15, TextColor = Color.FromArgb("#6B7B74") }));
                return;
            }
            response.EnsureSuccessStatusCode();
            var detail = await response.Content.ReadFromJsonAsync<Detail>();
            if (detail is null)
            {
                body.Add(Card(new Label { Text = Ui.T("productInfoUnavailable"), FontSize = 15, TextColor = Color.FromArgb("#6B7B74") }));
                return;
            }

            var p = detail.Product;
            var ingredientText = string.IsNullOrWhiteSpace(p.OriginalIngredients) ? p.Ingredients : p.OriginalIngredients;

            // 1. Product Header Card (matches Paketli Gıda Sonucu mockup)
            var headerGrid = new Grid
            {
                ColumnDefinitions = [new ColumnDefinition(new GridLength(50)), new ColumnDefinition(GridLength.Star)],
                ColumnSpacing = 12
            };
            headerGrid.Add(new Border
            {
                WidthRequest = 50,
                HeightRequest = 50,
                StrokeThickness = 0,
                BackgroundColor = Color.FromArgb("#EEF3F0"),
                StrokeShape = new RoundRectangle { CornerRadius = 14 },
                VerticalOptions = LayoutOptions.Start,
                Content = new Label
                {
                    Text = "📦",
                    FontSize = 22,
                    HorizontalTextAlignment = TextAlignment.Center,
                    VerticalTextAlignment = TextAlignment.Center
                }
            }, 0, 0);

            var titleStack = new VerticalStackLayout { Spacing = 3 };
            titleStack.Add(new Label
            {
                Text = (p.IsDemo ? "DEMO KAYIT" : Ui.T("catalogRecord")).ToUpperInvariant() + (string.IsNullOrWhiteSpace(p.Category) ? "" : " · " + p.Category.ToUpperInvariant()),
                FontSize = 10,
                FontAttributes = FontAttributes.Bold,
                TextColor = Color.FromArgb("#6B7B74")
            });
            titleStack.Add(new Label { Text = p.Name, FontSize = 20, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#18241F") });
            titleStack.Add(new Label { Text = $"{p.Brand} • {Ui.T("productCode")}: {p.Barcode}", FontSize = 12, TextColor = Color.FromArgb("#6B7B74") });
            headerGrid.Add(titleStack, 1, 0);

            var headerContent = new VerticalStackLayout { Spacing = 12 };
            headerContent.Add(headerGrid);
            headerContent.Add(DeviceFavorites.Button(this, new FavoriteItem("catalog", productId.ToString(), p.Name, p.Brand)));
            body.Add(Card(headerContent));

            // 2. Hero Status Banner (Color + Icon + Text — never color alone)
            var (bannerBg, bannerStroke, bannerFg, iconBg, iconSymbol) = AssessmentVisual(p.Assessment);
            var bannerGrid = new Grid { ColumnDefinitions = [new ColumnDefinition(new GridLength(38)), new ColumnDefinition(GridLength.Star)], ColumnSpacing = 12 };
            bannerGrid.Add(new Border
            {
                WidthRequest = 38,
                HeightRequest = 38,
                StrokeThickness = 0,
                BackgroundColor = Color.FromArgb(iconBg),
                StrokeShape = new RoundRectangle { CornerRadius = 19 },
                VerticalOptions = LayoutOptions.Start,
                Content = new Label
                {
                    Text = iconSymbol,
                    FontSize = 18,
                    FontAttributes = FontAttributes.Bold,
                    TextColor = Colors.White,
                    HorizontalTextAlignment = TextAlignment.Center,
                    VerticalTextAlignment = TextAlignment.Center
                }
            }, 0, 0);

            var bannerInfo = new VerticalStackLayout { Spacing = 6 };
            bannerInfo.Add(new Label { Text = p.Assessment.ToUpperInvariant(), FontSize = 14, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb(bannerFg) });
            bannerInfo.Add(new Label { Text = p.Note, FontSize = 13, TextColor = Color.FromArgb("#2C3B34") });
            bannerInfo.Add(new Border
            {
                Padding = new Thickness(10, 5),
                BackgroundColor = Color.FromArgb("#FFFFFFCC"),
                StrokeThickness = 0,
                HorizontalOptions = LayoutOptions.Start,
                StrokeShape = new RoundRectangle { CornerRadius = 8 },
                Content = new Label { Text = $"{Ui.T("informationSource")}: {p.Source}", FontSize = 11, TextColor = Color.FromArgb("#4B5C54") }
            });
            bannerGrid.Add(bannerInfo, 1, 0);
            body.Add(Card(bannerGrid, bannerBg, bannerStroke, 1.2));

            // 3. Personal Allergen / Diet Alert Panel
            await DeviceFoodPreferences.AppendAsync(this, body, ingredientText, p.IngredientsLanguage);

            // 4. Source & Verification Summary Card
            var sourceStack = new VerticalStackLayout { Spacing = 6 };
            sourceStack.Add(new Label { Text = Ui.T("productSourceCardTitle"), FontSize = 15, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#18241F") });
            sourceStack.Add(new Label
            {
                Text = p.IsDemo ? Ui.T("demoProductNote") : p.IsVerified ? "✓ " + Ui.T("sourceChecked") : "ⓘ " + Ui.T("sourceNotChecked"),
                FontSize = 13,
                TextColor = Color.FromArgb(p.IsVerified && !p.IsDemo ? "#0F8A43" : "#5E7168")
            });
            sourceStack.Add(new Label
            {
                Text = $"{Ui.T("languageLabel")}: {Known(p.IngredientsLanguage)} • {Ui.T("saleCountry")}: {Known(p.CountryCode)}\n{Ui.T("checkedDate")}: {p.LastCheckedUtc?.ToString("dd.MM.yyyy") ?? Ui.T("notVerified")}",
                FontSize = 12,
                TextColor = Color.FromArgb("#6B7B74")
            });
            if (Uri.TryCreate(p.SourceUrl, UriKind.Absolute, out var uri) && (uri.Scheme == "http" || uri.Scheme == "https"))
            {
                var sourceBtn = new Button
                {
                    Text = Ui.T("openSource") + " ↗",
                    BackgroundColor = Color.FromArgb("#EFF5F1"),
                    TextColor = Color.FromArgb("#0F8A43"),
                    FontSize = 13,
                    CornerRadius = 10
                };
                sourceBtn.Clicked += async (_, _) =>
                {
                    try { await Launcher.Default.OpenAsync(uri); }
                    catch (Exception ex) when (ex is InvalidOperationException or FeatureNotSupportedException)
                    { await DisplayAlertAsync(Ui.T("sourceTitle"), Ui.T("linkCouldNotOpen"), Ui.T("ok")); }
                };
                sourceStack.Add(sourceBtn);
            }
            body.Add(Card(sourceStack));

            // 5. Expandable Accordion: Full Ingredients + E-Codes + Translation
            var ingDetails = new VerticalStackLayout { Spacing = 10, IsVisible = true };
            ingDetails.Add(new Border
            {
                Padding = 12,
                BackgroundColor = Color.FromArgb("#F5F7F6"),
                Stroke = Color.FromArgb("#E5ECE8"),
                StrokeThickness = 1,
                StrokeShape = new RoundRectangle { CornerRadius = 10 },
                Content = new Label { Text = string.IsNullOrEmpty(p.OriginalIngredients) ? p.Ingredients : p.OriginalIngredients, FontSize = 13, TextColor = Color.FromArgb("#18241F") }
            });
            if (!string.IsNullOrEmpty(p.OriginalIngredients) && p.OriginalIngredients != p.Ingredients)
                ingDetails.Add(new Label { Text = p.Ingredients, FontSize = 13, TextColor = Color.FromArgb("#3D4F47") });

            var mentionedCodes = ECodeCatalog.ExtractMentionedCodes(ingredientText);
            if (mentionedCodes.Count > 0)
            {
                var codeWrap = new FlexLayout { Wrap = Microsoft.Maui.Layouts.FlexWrap.Wrap };
                foreach (var ec in mentionedCodes)
                {
                    var (cBg, cFg) = ec.RiskLevel switch
                    {
                        ECodeCatalog.RiskRestricted => ("#FDECEC", "#B91C1C"),
                        ECodeCatalog.RiskLow => ("#E8F7EE", "#0F8A43"),
                        _ => ("#FDF6DF", "#B5720C")
                    };
                    var codeBtn = new Button
                    {
                        Text = $"{ec.Code} · {ec.Name}",
                        BackgroundColor = Color.FromArgb(cBg),
                        TextColor = Color.FromArgb(cFg),
                        FontSize = 11,
                        FontAttributes = FontAttributes.Bold,
                        CornerRadius = 14,
                        Padding = new Thickness(10, 5),
                        Margin = new Thickness(0, 0, 6, 6)
                    };
                    var codeQuery = ec.Code;
                    codeBtn.Clicked += async (_, _) => await Navigation.PushModalAsync(new NavigationPage(new ECodeGlossaryPage(codeQuery)));
                    codeWrap.Add(codeBtn);
                }
                ingDetails.Add(codeWrap);
            }

            var translateBtn = new Button
            {
                Text = Ui.T("translateIngredients") + " →",
                BackgroundColor = Color.FromArgb("#0EA84B"),
                TextColor = Colors.White,
                FontSize = 13,
                FontAttributes = FontAttributes.Bold,
                CornerRadius = 10
            };
            translateBtn.Clicked += async (_, _) => await Navigation.PushAsync(new TranslationPage(ingredientText, string.IsNullOrWhiteSpace(p.IngredientsLanguage) ? "auto" : p.IngredientsLanguage));
            ingDetails.Add(translateBtn);
            body.Add(Accordion("≡ " + Ui.T("productIngredientsAccordion"), ingDetails));

            // 6. Expandable Accordion: Alternative Products (matches mockup compact card + green "Aç" button!)
            var altDetails = new VerticalStackLayout { Spacing = 10, IsVisible = true };
            altDetails.Add(new Label { Text = detail.AlternativeMessage, FontSize = 12, TextColor = Color.FromArgb("#6B7B74") });
            if (detail.Alternatives.Count == 0)
            {
                altDetails.Add(new Label { Text = Ui.T("noAlternatives"), FontSize = 13, TextColor = Color.FromArgb("#6B7B74") });
            }
            else
            {
                foreach (var alternative in detail.Alternatives)
                    altDetails.Add(AlternativeCard(alternative));
            }
            var altTitle = Ui.F(p.IsDemo ? "altDemoCountHeading" : "altCountHeading", detail.Alternatives.Count);
            body.Add(Accordion("⇄ " + altTitle, altDetails));

            // 7. Bottom Outline Correction Button
            var correction = new Button
            {
                Text = "✎ " + Ui.T("correctionSuggest"),
                BackgroundColor = Colors.White,
                TextColor = Color.FromArgb("#3D4F47"),
                BorderColor = Color.FromArgb("#D8E2DC"),
                BorderWidth = 1,
                CornerRadius = 14,
                FontSize = 14,
                FontAttributes = FontAttributes.Bold,
                Padding = new Thickness(14, 12)
            };
            correction.Clicked += async (_, _) => await Navigation.PushAsync(new CorrectionPage("catalog", productId.ToString(), p.Name, client));
            body.Add(correction);

            // 8. Disclaimer
            body.Add(new Label { Text = Ui.T("detailDisclaimer"), FontSize = 11, TextColor = Color.FromArgb("#7D8E86"), HorizontalTextAlignment = TextAlignment.Center });
        }
        catch (Exception ex) when (ex is HttpRequestException or System.Net.WebException or IOException or TaskCanceledException or System.Text.Json.JsonException)
        {
            body.Clear();
            var errStack = new VerticalStackLayout { Spacing = 10 };
            errStack.Add(new Label { Text = Ui.T("productLoadError"), FontSize = 14, TextColor = Color.FromArgb("#B91C1C") });
            var retry = new Button { Text = Ui.T("retry"), BackgroundColor = Color.FromArgb("#0EA84B"), TextColor = Colors.White, CornerRadius = 10 };
            retry.Clicked += async (_, _) => await LoadAsync();
            errStack.Add(retry);
            body.Add(Card(errStack));
        }
        finally { loading = false; }
    }

    private Border Accordion(string title, View content)
    {
        var chevron = new Label { Text = content.IsVisible ? "▴" : "▾", FontSize = 16, TextColor = Color.FromArgb("#5E7168"), VerticalTextAlignment = TextAlignment.Center };
        var header = new Grid { ColumnDefinitions = [new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto)], ColumnSpacing = 8 };
        header.Add(new Label { Text = title, FontSize = 15, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#18241F"), VerticalTextAlignment = TextAlignment.Center }, 0, 0);
        header.Add(chevron, 1, 0);

        var tap = new TapGestureRecognizer();
        tap.Tapped += (_, _) =>
        {
            content.IsVisible = !content.IsVisible;
            chevron.Text = content.IsVisible ? "▴" : "▾";
        };
        header.GestureRecognizers.Add(tap);

        var container = new VerticalStackLayout { Spacing = 10 };
        container.Add(header);
        container.Add(content);
        return Card(container);
    }

    private Border AlternativeCard(Alternative alternative)
    {
        var isDemo = alternative.Product.IsDemo;
        var dotColor = isDemo ? "#E09124" : "#0EA84B";
        var statusText = isDemo ? "▲ DEMO · Doğrulanmadı" : "● " + alternative.Product.Assessment;

        var row = new Grid { ColumnDefinitions = [new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto)], ColumnSpacing = 10 };
        var left = new VerticalStackLayout { Spacing = 3 };
        left.Add(new Label { Text = alternative.Product.Name, FontSize = 15, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#18241F") });
        left.Add(new Label { Text = $"{statusText} • {alternative.Product.Brand}", FontSize = 12, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb(dotColor) });
        left.Add(new Label { Text = alternative.Reason, FontSize = 12, TextColor = Color.FromArgb("#5E7168") });
        row.Add(left, 0, 0);

        var altId = alternative.Product.Id;
        var openBtn = new Button
        {
            Text = Ui.T("altOpenShort"),
            BackgroundColor = Color.FromArgb("#E8F7EE"),
            TextColor = Color.FromArgb("#0F8A43"),
            FontSize = 13,
            FontAttributes = FontAttributes.Bold,
            CornerRadius = 10,
            Padding = new Thickness(16, 8),
            VerticalOptions = LayoutOptions.Center
        };
        openBtn.Clicked += async (_, _) => await Navigation.PushAsync(new ProductDetailsPage(altId, client));
        row.Add(openBtn, 1, 0);

        return new Border
        {
            Content = row,
            Padding = 12,
            BackgroundColor = Color.FromArgb("#F9FBFA"),
            Stroke = Color.FromArgb("#E5ECE8"),
            StrokeThickness = 1,
            StrokeShape = new RoundRectangle { CornerRadius = 12 }
        };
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

    private static string Known(string value) => value.Length == 0 ? Ui.T("unspecified") : value;

    private sealed class Detail
    {
        public Product Product { get; set; } = new();
        public List<Alternative> Alternatives { get; set; } = [];
        public string AlternativeMessage { get; set; } = "";
    }
    private sealed class Alternative
    {
        public Product Product { get; set; } = new();
        public string Reason { get; set; } = "";
    }
    private sealed class Product
    {
        public int Id { get; set; }
        public string Name { get; set; } = "";
        public string Brand { get; set; } = "";
        public string Barcode { get; set; } = "";
        public string Category { get; set; } = "";
        public string Ingredients { get; set; } = "";
        public string Assessment { get; set; } = "";
        public string Note { get; set; } = "";
        public string Source { get; set; } = "";
        public string CountryCode { get; set; } = "";
        public string IngredientsLanguage { get; set; } = "";
        public string OriginalIngredients { get; set; } = "";
        public string SourceUrl { get; set; } = "";
        public DateTime? LastCheckedUtc { get; set; }
        public bool IsVerified { get; set; }
        public bool IsDemo { get; set; }
    }
}
