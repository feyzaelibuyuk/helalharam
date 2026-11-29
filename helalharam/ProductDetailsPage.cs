using System.Net.Http.Json;

namespace helalharam;

public sealed class ProductDetailsPage : ContentPage
{
    private readonly int productId;
    private readonly HttpClient client;
    private readonly VerticalStackLayout body = new() { Padding = 22, Spacing = 14 };
    private bool loading;
    public ProductDetailsPage(int id, HttpClient httpClient)
    {
        productId = id; client = httpClient; Title = Ui.T("productDetails");
        BackgroundColor = Color.FromArgb("#F8F8F4"); FlowDirection = Ui.Direction;
        Content = new ScrollView { Content = body };
        ToolbarItems.Add(new ToolbarItem(Ui.T("close"), null, async () => await Navigation.PopModalAsync()));
    }
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (!loading) await LoadAsync();
    }
    private void Text(string value, int size = 16) => body.Add(new Label { Text = value, FontSize = size, TextColor = Color.FromArgb("#20312C") });
    private async Task LoadAsync()
    {
        loading = true; body.Clear(); Text(Ui.T("loadingProduct"));
        try
        {
            using var response = await client.GetAsync($"api/products/{productId}");
            body.Clear();
            if (response.StatusCode == System.Net.HttpStatusCode.NotFound) { Text(Ui.T("productNotFound")); return; }
            response.EnsureSuccessStatusCode();
            var detail = await response.Content.ReadFromJsonAsync<Detail>();
            if (detail is null) { Text(Ui.T("productInfoUnavailable")); return; }
            var p = detail.Product;
            var correction = new Button { Text = Ui.T("correctionSuggest") };
            correction.Clicked += async (_, _) => await Navigation.PushAsync(new CorrectionPage("catalog", productId.ToString(), p.Name, client));
            body.Add(correction);
            body.Add(DeviceFavorites.Button(this, new HelalRehber.Shared.FavoriteItem("catalog", productId.ToString(), p.Name, p.Brand)));
            if (p.IsDemo) Text(Ui.T("demoProductNote"));
            Text(p.Name, 26); Text($"{p.Brand} • {Ui.T("category")}: {p.Category}"); Text($"{Ui.T("halalSourceAssessment")}: {p.Assessment}", 20); Text(p.Note);
            await DeviceFoodPreferences.AppendAsync(this,body,string.IsNullOrWhiteSpace(p.OriginalIngredients)?p.Ingredients:p.OriginalIngredients,p.IngredientsLanguage);
            Text(Ui.T("ingredients"), 20); Text(p.Ingredients);
            var translate=new Button {Text=Ui.T("translateIngredients")};
            translate.Clicked+=async(_,_)=>await Navigation.PushAsync(new TranslationPage(string.IsNullOrWhiteSpace(p.OriginalIngredients)?p.Ingredients:p.OriginalIngredients,string.IsNullOrWhiteSpace(p.IngredientsLanguage)?"auto":p.IngredientsLanguage));body.Add(translate);
            Text(Ui.T("originalLabelText"), 20); Text(string.IsNullOrEmpty(p.OriginalIngredients) ? Ui.T("notRecorded") : p.OriginalIngredients);
            Text($"{Ui.T("languageLabel")}: {Known(p.IngredientsLanguage)} • {Ui.T("saleCountry")}: {Known(p.CountryCode)}\n{Ui.T("productCode")}: {p.Barcode}");
            Text($"{Ui.T("informationSource")}: {p.Source}\n{Ui.T("checkedDate")}: {p.LastCheckedUtc?.ToString("dd.MM.yyyy") ?? Ui.T("notVerified")}");
            Text(p.IsDemo ? Ui.T("demoProductNote") : p.IsVerified ? Ui.T("sourceChecked") : Ui.T("sourceNotChecked"));
            if (Uri.TryCreate(p.SourceUrl, UriKind.Absolute, out var uri) && (uri.Scheme == "http" || uri.Scheme == "https"))
            {
                var source = new Button { Text = Ui.T("openSource") };
                source.Clicked += async (_, _) =>
                {
                    try { await Launcher.Default.OpenAsync(uri); }
                    catch (Exception ex) when (ex is InvalidOperationException or FeatureNotSupportedException) { await DisplayAlertAsync(Ui.T("sourceTitle"), Ui.T("linkCouldNotOpen"), Ui.T("ok")); }
                };
                body.Add(source);
            }
            Text(p.IsDemo ? Ui.T("demoAlternatives") : Ui.T("alternatives"), 22);
            Text(detail.AlternativeMessage);
            foreach (var alternative in detail.Alternatives)
            {
                Text(alternative.Product.Name, 19); Text(alternative.Reason);
                Text(alternative.Product.Ingredients); Text($"{Ui.T("informationSource")}: {alternative.Product.Source}");
                var id = alternative.Product.Id;
                var button = new Button { Text = Ui.T("alternativeDetails"), BackgroundColor = Color.FromArgb("#245342"), TextColor = Colors.White };
                button.Clicked += async (_, _) => await Navigation.PushAsync(new ProductDetailsPage(id, client));
                body.Add(button);
            }
            if (detail.Alternatives.Count == 0) Text(Ui.T("noAlternatives"));
            Text(Ui.T("detailDisclaimer"), 13);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or System.Text.Json.JsonException)
        {
            body.Clear(); Text(Ui.T("productLoadError"));
            var retry = new Button { Text = Ui.T("retry") }; retry.Clicked += async (_, _) => await LoadAsync(); body.Add(retry);
        }
        finally { loading = false; }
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
