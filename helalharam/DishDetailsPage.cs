using System.Net.Http.Json;

namespace helalharam;

public sealed class DishDetailsPage : ContentPage
{
    private readonly HttpClient client;
    private readonly int id;
    private readonly VerticalStackLayout body = new() { Padding = 22, Spacing = 14 };
    private bool loading;
    public DishDetailsPage(int restaurantId, HttpClient httpClient)
    {
        id = restaurantId; client = httpClient; Title = Ui.T("dishDetailsTitle");
        BackgroundColor = Color.FromArgb("#F4F7F2"); FlowDirection = Ui.Direction; Content = new ScrollView { Content = body };
        ToolbarItems.Add(new ToolbarItem(Ui.T("close"), null, async () => await Navigation.PopModalAsync()));
    }
    protected override async void OnAppearing() { base.OnAppearing(); if (!loading) await LoadAsync(); }
    private void Text(string value, int size = 16) => body.Add(new Label { Text = value, FontSize = size, TextColor = Color.FromArgb("#20312C") });
    private async Task LoadAsync()
    {
        loading = true; body.Clear(); Text(Ui.T("loadingDish"));
        try
        {
            using var response = await client.GetAsync($"api/restaurants/{id}");
            body.Clear();
            if (response.StatusCode == System.Net.HttpStatusCode.NotFound) { Text(Ui.T("dishNotFoundScope")); return; }
            response.EnsureSuccessStatusCode();
            var detail = await response.Content.ReadFromJsonAsync<Detail>();
            if (detail is null) { Text(Ui.T("dishInfoUnavailable")); Retry(); return; }
            var r = detail.Restaurant;
            var correction = new Button { Text = Ui.T("correctionSuggest") };
            correction.Clicked += async (_, _) => await Navigation.PushAsync(new CorrectionPage("restaurant", id.ToString(), r.Name + " · " + r.Dish, client));
            body.Add(correction);
            if (r.IsDemo) Text(Ui.T("dishDemoNote"));
            Text(r.Dish, 26); Text(r.Name, 22);
            Text($"{Ui.T("saleCountry")}: {(r.CountryCode == "TR" ? Ui.T("unknownCountry") : Ui.T("unspecified"))}\n{Ui.T("city")}: {Known(r.City)}\n{Ui.T("branch")}: {Known(r.Branch)}");
            Text(Ui.T("askBusinessTitle"), 20); Text(detail.Note);
            Text(Ui.T("confirmedIngredients"), 20); Text(string.IsNullOrWhiteSpace(r.ConfirmedIngredients) ? Ui.T("businessIngredientsMissing") : r.ConfirmedIngredients);
            Text(Ui.T("possibleIngredientsUnverified"), 20); Text(Known(r.PossibleIngredients));
            Text($"{Ui.T("informationSource")}: {Known(r.InformationSource)}\n{Ui.T("recordCheck")}: {r.LastCheckedUtc?.ToString("dd.MM.yyyy") ?? Ui.T("sourceNotVerified")}\n{Ui.T("languageLabel")}: {Known(r.Language)}");
            Text(Ui.T("businessQuestions"), 20); Text(detail.Questions);
            Text(Ui.T("alternativeDish"), 20); Text(Ui.T("dishAlternativeNote"));
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or System.Text.Json.JsonException)
        { body.Clear(); Text(Ui.T("dishLoadError")); Retry(); }
        finally { loading = false; }
    }
    private static string Known(string value) => string.IsNullOrWhiteSpace(value) ? Ui.T("unspecified") : value;
    private void Retry() { var button = new Button { Text = Ui.T("retry") }; button.Clicked += async (_, _) => { if (!loading) await LoadAsync(); }; body.Add(button); }
    private sealed class Detail
    {
        public Restaurant Restaurant { get; set; } = new();
        public string Questions { get; set; } = "";
        public string Note { get; set; } = "";
    }
    private sealed class Restaurant
    {
        public string Name { get; set; } = "";
        public string Dish { get; set; } = "";
        public string CountryCode { get; set; } = "";
        public string City { get; set; } = "";
        public string Branch { get; set; } = "";
        public string Language { get; set; } = "";
        public string ConfirmedIngredients { get; set; } = "";
        public string PossibleIngredients { get; set; } = "";
        public string InformationSource { get; set; } = "";
        public bool IsDemo { get; set; }
        public DateTime? LastCheckedUtc { get; set; }
    }
}
