using System.Net.Http.Json;
using Microsoft.Maui.Controls.Shapes;

namespace helalharam;

public sealed class DishDetailsPage : ContentPage
{
    private readonly HttpClient client;
    private readonly int id;
    private readonly VerticalStackLayout body = new() { Padding = new Thickness(18, 16, 18, 28), Spacing = 14 };
    private bool loading;

    public DishDetailsPage(int restaurantId, HttpClient httpClient)
    {
        id = restaurantId;
        client = httpClient;
        Title = Ui.T("dishDetailsTitle");
        BackgroundColor = Color.FromArgb("#F7F9F8");
        FlowDirection = Ui.Direction;
        Content = new ScrollView { Content = body };
        ToolbarItems.Add(new ToolbarItem(Ui.T("close"), null, async () => await Navigation.PopModalAsync()));
    }

    protected override async void OnAppearing() { base.OnAppearing(); if (!loading) await LoadAsync(); }

    private static Border Card(View content, string bg = "#FFFFFF", string stroke = "#E5ECE8") => new()
    {
        Content = content,
        Padding = 16,
        BackgroundColor = Color.FromArgb(bg),
        Stroke = Color.FromArgb(stroke),
        StrokeThickness = 1,
        StrokeShape = new RoundRectangle { CornerRadius = 16 }
    };

    private async Task LoadAsync()
    {
        loading = true;
        body.Clear();
        body.Add(Card(new Label { Text = Ui.T("loadingDish"), FontSize = 14, TextColor = Color.FromArgb("#6B7B74") }));
        try
        {
            using var response = await client.GetAsync($"api/restaurants/{id}");
            body.Clear();
            if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
            {
                body.Add(Card(new Label { Text = Ui.T("dishNotFoundScope"), FontSize = 14, TextColor = Color.FromArgb("#6B7B74") }));
                return;
            }
            response.EnsureSuccessStatusCode();
            var detail = await response.Content.ReadFromJsonAsync<Detail>();
            if (detail is null)
            {
                body.Add(Card(new Label { Text = Ui.T("dishInfoUnavailable"), FontSize = 14 }));
                Retry();
                return;
            }

            var r = detail.Restaurant;

            // Open Food / Restaurant Mode Amber Banner (matches Restoran Menüsü mockup!)
            var banner = new Grid { ColumnDefinitions = [new ColumnDefinition(new GridLength(36)), new ColumnDefinition(GridLength.Star)], ColumnSpacing = 10 };
            banner.Add(new Label { Text = "🍴", FontSize = 22 }, 0, 0);
            banner.Add(new VerticalStackLayout
            {
                Spacing = 3,
                Children =
                {
                    new Label { Text = Ui.T("menuOpenFoodModeTitle"), FontSize = 14, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#9A5B0E") },
                    new Label { Text = detail.Note, FontSize = 12, TextColor = Color.FromArgb("#7A520C") }
                }
            }, 1, 0);
            body.Add(Card(banner, "#FDF6DF", "#EAD89B"));

            // Dish Summary Card
            var dishStack = new VerticalStackLayout { Spacing = 8 };
            var topGrid = new Grid { ColumnDefinitions = [new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto)], ColumnSpacing = 8 };
            topGrid.Add(new VerticalStackLayout
            {
                Spacing = 2,
                Children =
                {
                    new Label { Text = r.Dish, FontSize = 20, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#18241F") },
                    new Label { Text = $"{r.Name} · {Known(r.City)} · {Known(r.Branch)}", FontSize = 13, TextColor = Color.FromArgb("#6B7B74") }
                }
            }, 0, 0);
            topGrid.Add(new Border
            {
                Padding = new Thickness(10, 5),
                BackgroundColor = Color.FromArgb("#FDF6DF"),
                StrokeThickness = 0,
                VerticalOptions = LayoutOptions.Start,
                StrokeShape = new RoundRectangle { CornerRadius = 10 },
                Content = new Label { Text = r.IsDemo ? "DEMO" : "⚠ " + Ui.T("askBusiness"), FontSize = 11, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#B5720C") }
            }, 1, 0);
            dishStack.Add(topGrid);
            dishStack.Add(new Border
            {
                Padding = 12,
                BackgroundColor = Color.FromArgb("#F5F7F6"),
                Stroke = Color.FromArgb("#E5ECE8"),
                StrokeShape = new RoundRectangle { CornerRadius = 10 },
                Content = new Label { Text = $"{Ui.T("possibleIngredientsUnverified")}: {Known(r.PossibleIngredients)}", FontSize = 13, TextColor = Color.FromArgb("#2C3B34") }
            });
            dishStack.Add(new Label { Text = $"{Ui.T("confirmedIngredients")}: {(string.IsNullOrWhiteSpace(r.ConfirmedIngredients) ? Ui.T("businessIngredientsMissing") : r.ConfirmedIngredients)}", FontSize = 12, TextColor = Color.FromArgb("#5E7168") });
            dishStack.Add(new Label { Text = $"{Ui.T("informationSource")}: {Known(r.InformationSource)} · {r.LastCheckedUtc?.ToString("dd.MM.yyyy") ?? Ui.T("sourceNotVerified")}", FontSize = 11, TextColor = Color.FromArgb("#7D8E86") });
            body.Add(Card(dishStack));

            // Personal Allergen Check on dish ingredients
            var dishText = string.Join(", ", new[] { r.Dish, r.ConfirmedIngredients, r.PossibleIngredients }.Where(s => !string.IsNullOrWhiteSpace(s)));
            await DeviceFoodPreferences.AppendAsync(this, body, dishText, string.IsNullOrWhiteSpace(r.Language) ? "tr" : r.Language);

            // Business Questions Card (matches İŞLETMEYE NE SORAYIM? mockup!)
            var qStack = new VerticalStackLayout { Spacing = 10 };
            qStack.Add(new Label { Text = Ui.T("businessQuestions").ToUpperInvariant(), FontSize = 12, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#5E7168") });
            foreach (var qLine in detail.Questions.Split(['\n', ';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                var qRow = new Grid { ColumnDefinitions = [new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star)], ColumnSpacing = 8 };
                qRow.Add(new Label { Text = "?", FontSize = 16, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#D93838"), VerticalTextAlignment = TextAlignment.Start }, 0, 0);
                qRow.Add(new Label { Text = qLine, FontSize = 13, TextColor = Color.FromArgb("#18241F") }, 1, 0);
                qStack.Add(Card(qRow, "#F9FBFA"));
            }
            var cardsBtn = new Button
            {
                Text = "🔊 " + Ui.T("menuQuestionCards"),
                BackgroundColor = Color.FromArgb("#EAF2FD"),
                TextColor = Color.FromArgb("#1D5ED6"),
                FontAttributes = FontAttributes.Bold,
                FontSize = 13,
                CornerRadius = 10
            };
            cardsBtn.Clicked += async (_, _) => await Navigation.PushAsync(new QuestionCardsPage());
            qStack.Add(cardsBtn);
            body.Add(Card(qStack));

            // Outline Correction Button
            var correction = new Button
            {
                Text = "✎ " + Ui.T("correctionSuggest"),
                BackgroundColor = Colors.White,
                TextColor = Color.FromArgb("#3D4F47"),
                BorderColor = Color.FromArgb("#D8E2DC"),
                BorderWidth = 1,
                CornerRadius = 14,
                FontAttributes = FontAttributes.Bold,
                Padding = new Thickness(14, 12)
            };
            correction.Clicked += async (_, _) => await Navigation.PushAsync(new CorrectionPage("restaurant", id.ToString(), r.Name + " · " + r.Dish, client));
            body.Add(correction);
        }
        catch (Exception ex) when (ex is HttpRequestException or System.Net.WebException or IOException or TaskCanceledException or System.Text.Json.JsonException)
        {
            body.Clear();
            body.Add(Card(new Label { Text = Ui.T("dishLoadError"), FontSize = 14, TextColor = Color.FromArgb("#B91C1C") }, "#FDECEC", "#F3BDBD"));
            Retry();
        }
        finally { loading = false; }
    }

    private static string Known(string value) => string.IsNullOrWhiteSpace(value) ? Ui.T("unspecified") : value;

    private void Retry()
    {
        var button = new Button { Text = Ui.T("retry"), BackgroundColor = Color.FromArgb("#0EA84B"), TextColor = Colors.White, CornerRadius = 12 };
        button.Clicked += async (_, _) => { if (!loading) await LoadAsync(); };
        body.Add(button);
    }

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
