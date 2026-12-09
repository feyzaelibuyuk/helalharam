using System.Net.Http.Json;

namespace helalharam;

public partial class MainPage : ContentPage
{
    private HttpClient _httpClient = ApiConfig.CreateClient();
    private bool _showRestaurants;
    private bool _hasLoaded;

    private HttpClient Client
    {
        get
        {
            if (_httpClient.BaseAddress != ApiConfig.BaseUri)
                _httpClient = ApiConfig.CreateClient();
            return _httpClient;
        }
    }

    public MainPage()
    {
        InitializeComponent();
        FlowDirection = Ui.Direction;
        LangBadge.Text = Ui.Language.ToUpperInvariant();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        LangBadge.Text = Ui.Language.ToUpperInvariant();
        if (!_hasLoaded)
        {
            _hasLoaded = true;
            await LoadResultsAsync();
        }
    }

    private async void OnSearchClicked(object? sender, EventArgs e) => await LoadResultsAsync();
    private async void OnSearchCompleted(object? sender, EventArgs e) => await LoadResultsAsync();

    private async void OnProductsClicked(object? sender, EventArgs e)
    {
        _showRestaurants = false;
        CountryEntry.IsVisible = true;
        CityEntry.IsVisible = false;
        ProductsButton.BackgroundColor = Color.FromArgb("#0EA84B");
        ProductsButton.TextColor = Colors.White;
        ProductsButton.BorderWidth = 0;
        RestaurantsButton.BackgroundColor = Colors.White;
        RestaurantsButton.TextColor = Color.FromArgb("#4B5C54");
        RestaurantsButton.BorderColor = Color.FromArgb("#DFE7E2");
        RestaurantsButton.BorderWidth = 1;
        await LoadResultsAsync();
    }

    private async void OnRestaurantsClicked(object? sender, EventArgs e)
    {
        _showRestaurants = true;
        CountryEntry.IsVisible = false;
        CityEntry.IsVisible = true;
        RestaurantsButton.BackgroundColor = Color.FromArgb("#0EA84B");
        RestaurantsButton.TextColor = Colors.White;
        RestaurantsButton.BorderWidth = 0;
        ProductsButton.BackgroundColor = Colors.White;
        ProductsButton.TextColor = Color.FromArgb("#4B5C54");
        ProductsButton.BorderColor = Color.FromArgb("#DFE7E2");
        ProductsButton.BorderWidth = 1;
        await LoadResultsAsync();
    }

    private async Task LoadResultsAsync()
    {
        var country = CountryEntry.Text?.Trim() ?? "";
        if (!_showRestaurants && country.Length > 0 &&
            (country.Length != 2 || !country.All(c => c is >= 'A' and <= 'Z' or >= 'a' and <= 'z')))
        {
            ConnectionStatus.Text = Ui.T("countryInvalid");
            ResultsList.ItemsSource = Array.Empty<CatalogCard>();
            ResultCount.Text = Ui.T("countryFix");
            return;
        }
        ConnectionStatus.Text = Ui.T("loading");
        var query = Uri.EscapeDataString(SearchEntry.Text?.Trim() ?? "");
        try
        {
            if (_showRestaurants)
            {
                var records = await Client.GetFromJsonAsync<List<RestaurantDto>>($"api/restaurants?q={query}&city={Uri.EscapeDataString(CityEntry.Text?.Trim() ?? "")}") ?? [];
                ResultsList.ItemsSource = records.Select(r => new CatalogCard(
                    r.Dish,
                    $"{r.Name} • {r.City}",
                    r.PossibleIngredients,
                    $"Sorulabilecekler: {r.Questions}",
                    $"{(r.IsDemo ? "DEMO · Kurgu işletme" : "Kaynak bilgisi doğrulanmalı")} · {r.Branch} · {r.InformationSource}",
                    "⚠ " + Ui.T("askBusiness"),
                    "#FDF6DF",
                    "#B5720C",
                    "#FDF5E6",
                    "🍽",
                    RestaurantId: r.Id)).ToList();
                ResultCount.Text = Ui.F("homeViewAll", records.Count);
            }
            else
            {
                var records = await Client.GetFromJsonAsync<List<ProductDto>>($"api/products?q={query}&country={Uri.EscapeDataString(CountryEntry.Text?.Trim() ?? "")}") ?? [];
                ResultsList.ItemsSource = records.Select(p =>
                {
                    var (badgeBg, badgeFg, symbol) = BadgeStyle(p.Assessment);
                    return new CatalogCard(
                        p.Name,
                        $"{p.Brand} • {p.Barcode}",
                        p.Ingredients,
                        p.Note,
                        $"Kaynak: {p.Source}",
                        $"{symbol} {p.Assessment}",
                        badgeBg,
                        badgeFg,
                        "#EEF3F0",
                        "📦",
                        ProductId: p.Id);
                }).ToList();
                ResultCount.Text = Ui.F("homeViewAll", records.Count);
            }
            ConnectionStatus.Text = "";
        }
        catch (Exception ex) when (ex is HttpRequestException or System.Net.WebException or IOException or System.Text.Json.JsonException)
        {
            ResultsList.ItemsSource = Array.Empty<CatalogCard>();
            ResultCount.Text = Ui.T("notLoaded");
            ConnectionStatus.Text = Ui.T("apiUnavailable");
        }
        catch (TaskCanceledException)
        {
            ConnectionStatus.Text = Ui.T("apiTimeout");
        }
    }

    private static (string Bg, string Fg, string Symbol) BadgeStyle(string assessment)
    {
        var text = (assessment ?? "").ToLowerInvariant();
        if (text.Contains("uygun değil") || text.Contains("kısıtlı") || text.Contains("haram"))
            return ("#FDECEC", "#B91C1C", "⛔");
        if (text.Contains("risk bulunmadı") || text == "uygun")
            return ("#E8F7EE", "#0F8A43", "✓");
        return ("#FDF6DF", "#B5720C", "⚠");
    }

    private async void OnOcrClicked(object? sender, EventArgs e) =>
        await Navigation.PushModalAsync(new NavigationPage(new OcrPage(0)));

    private async void OnMenuOcrClicked(object? sender, EventArgs e) =>
        await Navigation.PushModalAsync(new NavigationPage(new OcrPage(1)));

    private async void OnScanBarcodeClicked(object? sender, EventArgs e) =>
        await Navigation.PushModalAsync(new NavigationPage(new BarcodeScannerPage(Client)));

    private async void OnECodesClicked(object? sender, EventArgs e) =>
        await Navigation.PushModalAsync(new NavigationPage(new ECodeGlossaryPage()));

    private async void OnNotificationsClicked(object? sender, EventArgs e) =>
        await Navigation.PushModalAsync(new NavigationPage(new CommunityPage(true)));

    private async void OnOffBarcodeClicked(object? sender, EventArgs e)
    {
        var code = OffBarcodeEntry.Text?.Trim() ?? "";
        if (!ProductBarcode.IsValid(code))
        {
            await DisplayAlertAsync(Ui.T("barcode"), Ui.T("barcodeInvalid"), Ui.T("ok"));
            return;
        }
        await Navigation.PushModalAsync(new NavigationPage(new OffProductPage(code, Client)));
    }

    private async void OnDishDetailsClicked(object? sender, EventArgs e)
    {
        if (sender is Button { BindingContext: CatalogCard card } && card.RestaurantId > 0)
            await Navigation.PushModalAsync(new NavigationPage(new DishDetailsPage(card.RestaurantId, Client)));
    }

    private async void OnDetailsClicked(object? sender, EventArgs e)
    {
        if (sender is Button { BindingContext: CatalogCard card } && card.ProductId > 0)
            await Navigation.PushModalAsync(new NavigationPage(new ProductDetailsPage(card.ProductId, Client)));
    }

    private sealed record CatalogCard(
        string Title,
        string Subtitle,
        string Details,
        string Note,
        string Source,
        string StatusBadge,
        string BadgeBg,
        string BadgeFg,
        string IconBg,
        string IconText,
        int ProductId = 0,
        int RestaurantId = 0)
    {
        public bool IsProduct => ProductId > 0;
        public bool IsRestaurant => RestaurantId > 0;
    }

    private sealed class ProductDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = "";
        public string Brand { get; set; } = "";
        public string Barcode { get; set; } = "";
        public string Ingredients { get; set; } = "";
        public string Assessment { get; set; } = "Bilgi bekleniyor";
        public string Note { get; set; } = "";
        public string Source { get; set; } = "";
    }

    private sealed class RestaurantDto
    {
        public int Id { get; set; }
        public string City { get; set; } = "";
        public string Branch { get; set; } = "";
        public bool IsDemo { get; set; }
        public string Name { get; set; } = "";
        public string Dish { get; set; } = "";
        public string PossibleIngredients { get; set; } = "";
        public string Questions { get; set; } = "";
        public string InformationSource { get; set; } = "";
    }
}
