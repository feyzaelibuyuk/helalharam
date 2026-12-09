using HelalRehber.Shared;
using Microsoft.Maui.Controls.Shapes;
using System.Text.Json;

namespace helalharam;

public sealed class FoodPreferencesPage : ContentPage
{
    private readonly Dictionary<string, CheckBox> allergens = new();
    private readonly Picker diet = new() { Title = "Özel diyet", ItemsSource = new[] { "Seçilmedi", "Vejetaryen", "Vegan" }, SelectedIndex = 0, TextColor = Color.FromArgb("#18241F") };
    private readonly CheckBox gluten = new() { Color = Color.FromArgb("#0EA84B") };
    private readonly CheckBox lactose = new() { Color = Color.FromArgb("#0EA84B") };
    private readonly Editor custom = new() { Placeholder = "Virgülle ayrılmış ek kaçınılan içerikler (en fazla 8)", MaxLength = 500, HeightRequest = 90, BackgroundColor = Color.FromArgb("#F5F7F6"), TextColor = Color.FromArgb("#18241F") };
    private readonly Label status = new() { FontSize = 13, TextColor = Color.FromArgb("#0F8A43") };
    private bool loaded, busy;

    public FoodPreferencesPage()
    {
        Title = "Alerjen / diyet tercihleri";
        BackgroundColor = Color.FromArgb("#F7F9F8");
        FlowDirection = Ui.Direction;

        var body = new VerticalStackLayout { Padding = new Thickness(18, 16, 18, 28), Spacing = 14 };
        body.Add(new Label { Text = "Kişisel Alerjen ve Diyet Tercihleri", FontSize = 23, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#18241F") });
        body.Add(new Label { Text = "Seçimler cihazın güvenli deposunda saklanır; barkod, ürün detayı, etiket OCR ve menü ekranlarında otomatik uyarı verir.", FontSize = 13, TextColor = Color.FromArgb("#5E7168") });

        var allergenStack = new VerticalStackLayout { Spacing = 8 };
        allergenStack.Add(new Label { Text = "ALERJEN HASSASİYETİ (14 GRUP)", FontSize = 12, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#5E7168") });
        foreach (var a in FoodPreferenceRules.All)
        {
            var box = new CheckBox { Color = Color.FromArgb("#0EA84B"), VerticalOptions = LayoutOptions.Center };
            allergens[a.Id] = box;
            var row = new Grid { ColumnDefinitions = [new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star)], ColumnSpacing = 8 };
            row.Add(box, 0, 0);
            row.Add(new Label { Text = a.Name, FontSize = 14, TextColor = Color.FromArgb("#18241F"), VerticalTextAlignment = TextAlignment.Center }, 1, 0);
            allergenStack.Add(row);
        }
        body.Add(Card(allergenStack));

        var dietStack = new VerticalStackLayout { Spacing = 10 };
        dietStack.Add(new Label { Text = "ÖZEL DİYET VE KAÇINILANLAR", FontSize = 12, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#5E7168") });
        dietStack.Add(diet);

        var glutenRow = new Grid { ColumnDefinitions = [new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star)], ColumnSpacing = 8 };
        glutenRow.Add(gluten, 0, 0);
        glutenRow.Add(new Label { Text = "Glutenden kaçınma (glutensiz onayı değildir)", FontSize = 13, TextColor = Color.FromArgb("#18241F"), VerticalTextAlignment = TextAlignment.Center }, 1, 0);
        dietStack.Add(glutenRow);

        var lactoseRow = new Grid { ColumnDefinitions = [new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star)], ColumnSpacing = 8 };
        lactoseRow.Add(lactose, 0, 0);
        lactoseRow.Add(new Label { Text = "Laktozdan kaçınma (süt alerjisiyle aynı değildir)", FontSize = 13, TextColor = Color.FromArgb("#18241F"), VerticalTextAlignment = TextAlignment.Center }, 1, 0);
        dietStack.Add(lactoseRow);

        dietStack.Add(new Border
        {
            Padding = 8,
            BackgroundColor = Color.FromArgb("#F5F7F6"),
            Stroke = Color.FromArgb("#E5ECE8"),
            StrokeShape = new RoundRectangle { CornerRadius = 12 },
            Content = custom
        });
        body.Add(Card(dietStack));

        var save = new Button
        {
            Text = "✓ Tercihleri cihazda kaydet",
            BackgroundColor = Color.FromArgb("#0EA84B"),
            TextColor = Colors.White,
            FontAttributes = FontAttributes.Bold,
            FontSize = 15,
            CornerRadius = 14,
            Padding = new Thickness(16, 13)
        };
        save.Clicked += async (_, _) =>
        {
            if (busy) return;
            busy = true;
            try
            {
                var value = new FoodPreferences
                {
                    Allergens = allergens.Where(x => x.Value.IsChecked).Select(x => x.Key).ToArray(),
                    Diet = new[] { "none", "vegetarian", "vegan" }[Math.Max(0, diet.SelectedIndex)],
                    AvoidGluten = gluten.IsChecked,
                    AvoidLactose = lactose.IsChecked,
                    Custom = custom.Text ?? ""
                };
                var errors = FoodPreferenceRules.Validate(value);
                if (errors.Count > 0) { status.TextColor = Color.FromArgb("#B91C1C"); status.Text = string.Join("\n", errors); return; }
                await SecureStorage.Default.SetAsync(DeviceFoodPreferences.Key, JsonSerializer.Serialize(value));
                DeviceFoodPreferences.Changed();
                status.TextColor = Color.FromArgb("#0F8A43");
                status.Text = "Tercihler kaydedildi. Önceki ekrana dönünce kişisel uyarılar güncellenir; metin/çeviri korunur.";
            }
            catch (Exception) { status.TextColor = Color.FromArgb("#B91C1C"); status.Text = "Güvenli depoya kaydedilemedi. Girdileriniz korunuyor; yeniden deneyin."; }
            finally { busy = false; }
        };
        body.Add(save);

        var clear = new Button
        {
            Text = "Tüm kişisel filtreleri temizle",
            BackgroundColor = Colors.White,
            TextColor = Color.FromArgb("#B91C1C"),
            BorderColor = Color.FromArgb("#F3BDBD"),
            BorderWidth = 1,
            CornerRadius = 12,
            FontSize = 13
        };
        clear.Clicked += (_, _) =>
        {
            if (busy) return;
            try
            {
                SecureStorage.Default.Remove(DeviceFoodPreferences.Key);
                DeviceFoodPreferences.Changed();
                Apply(new());
                status.TextColor = Color.FromArgb("#4B5C54");
                status.Text = "Kişisel filtreler bu cihazdan temizlendi.";
            }
            catch (Exception) { status.TextColor = Color.FromArgb("#B91C1C"); status.Text = "Tercihler temizlenemedi; cihazın güvenli deposunu kontrol edin."; }
        };
        body.Add(clear);
        body.Add(status);
        body.Add(new Label { Text = FoodPreferenceRules.Limits, FontSize = 11, TextColor = Color.FromArgb("#7D8E86") });

        ToolbarItems.Add(new ToolbarItem(Ui.T("close"), null, async () =>
        {
            if (Navigation.NavigationStack.Count > 1) await Navigation.PopAsync();
            else await Navigation.PopModalAsync();
        }));
        Content = new ScrollView { Content = body };
    }

    private static Border Card(View content) => new()
    {
        Content = content,
        Padding = 16,
        BackgroundColor = Colors.White,
        Stroke = Color.FromArgb("#E5ECE8"),
        StrokeThickness = 1,
        StrokeShape = new RoundRectangle { CornerRadius = 16 }
    };

    private void Apply(FoodPreferences p)
    {
        foreach (var a in allergens) a.Value.IsChecked = p.Allergens.Contains(a.Key);
        diet.SelectedIndex = Array.IndexOf(new[] { "none", "vegetarian", "vegan" }, p.Diet);
        gluten.IsChecked = p.AvoidGluten;
        lactose.IsChecked = p.AvoidLactose;
        custom.Text = p.Custom;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (loaded) return;
        loaded = true;
        try { Apply(FoodPreferenceRules.Read(await SecureStorage.Default.GetAsync(DeviceFoodPreferences.Key))); }
        catch (Exception) { status.TextColor = Color.FromArgb("#B91C1C"); status.Text = "Kayıtlı tercihler okunamadı; bu ekranda görünen seçimler kayıtlı sayılmaz."; }
    }
}
