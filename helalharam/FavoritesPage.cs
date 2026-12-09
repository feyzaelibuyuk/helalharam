using HelalRehber.Shared;
using Microsoft.Maui.Controls.Shapes;
using System.Text.Json;

namespace helalharam;

internal static class DeviceFavorites
{
    private const string StorageKey = "favorites-v1";
    public static List<FavoriteItem> Read() => FavoriteList.Read(Preferences.Default.Get(StorageKey, "[]"));

    public static bool Save(FavoriteItem item)
    {
        var items = Read();
        if (!FavoriteList.Add(items, item)) return false;
        Preferences.Default.Set(StorageKey, JsonSerializer.Serialize(items));
        return true;
    }

    public static bool SetTag(FavoriteItem item, string tag)
    {
        var items = Read();
        if (!FavoriteList.SetTag(items, item.Kind, item.Id, tag)) return false;
        Preferences.Default.Set(StorageKey, JsonSerializer.Serialize(items));
        return true;
    }

    public static bool Toggle(FavoriteItem item)
    {
        var items = Read();
        if (items.RemoveAll(x => x.Key == item.Key) == 0 && !FavoriteList.Add(items, item)) return false;
        Preferences.Default.Set(StorageKey, JsonSerializer.Serialize(items));
        return true;
    }

    public static void Remove(FavoriteItem item)
    {
        var items = Read();
        items.RemoveAll(x => x.Key == item.Key);
        Preferences.Default.Set(StorageKey, JsonSerializer.Serialize(items));
    }

    public static void Clear() => Preferences.Default.Remove(StorageKey);

    public static Button Button(ContentPage page, FavoriteItem item)
    {
        var button = new Button { CornerRadius = 12, FontAttributes = FontAttributes.Bold, FontSize = 14 };
        void Sync()
        {
            var existing = Read().FirstOrDefault(x => x.Key == item.Key);
            if (existing is null)
            {
                button.Text = "♡ " + Ui.T("favorites");
                button.BackgroundColor = Color.FromArgb("#0EA84B");
                button.TextColor = Colors.White;
            }
            else if (existing.ListTag == FavoriteList.TagUncertain)
            {
                button.Text = Ui.T("favoritesInUncertainList");
                button.BackgroundColor = Color.FromArgb("#FDF6DF");
                button.TextColor = Color.FromArgb("#B5720C");
            }
            else
            {
                button.Text = Ui.T("favoritesInSafeList");
                button.BackgroundColor = Color.FromArgb("#E8F7EE");
                button.TextColor = Color.FromArgb("#0F8A43");
            }
        }

        Sync();
        button.Clicked += async (_, _) =>
        {
            try
            {
                var existing = Read().FirstOrDefault(x => x.Key == item.Key);
                if (existing is null)
                {
                    var addSafe = Ui.T("favoritesAddSafe");
                    var addUncertain = Ui.T("favoritesAddUncertain");
                    var choice = await page.DisplayActionSheetAsync(Ui.T("favoritesChooseListTitle"), Ui.T("cancel"), null, addSafe, addUncertain);
                    if (choice != addSafe && choice != addUncertain) return;
                    var tag = choice == addUncertain ? FavoriteList.TagUncertain : FavoriteList.TagSafe;
                    if (!Save(item with { ListTag = tag }))
                        await page.DisplayAlertAsync(Ui.T("favorites"), "Favori alanı doldu. Bir ürünü çıkarıp tekrar deneyin.", Ui.T("ok"));
                }
                else
                {
                    var isSafe = existing.ListTag == FavoriteList.TagSafe;
                    var moveText = Ui.T(isSafe ? "favoritesMoveToUncertain" : "favoritesMoveToSafe");
                    var removeText = Ui.T("removeFavorite");
                    var choice = await page.DisplayActionSheetAsync(Ui.T("favoritesManageTitle"), Ui.T("cancel"), removeText, moveText);
                    if (choice == removeText) Remove(existing);
                    else if (choice == moveText) SetTag(existing, isSafe ? FavoriteList.TagUncertain : FavoriteList.TagSafe);
                }
                Sync();
            }
            catch (Exception)
            {
                await page.DisplayAlertAsync(Ui.T("favorites"), "Favoriler kaydedilemedi. Tekrar deneyin.", Ui.T("ok"));
            }
        };
        return button;
    }
}

public sealed class FavoritesPage : ContentPage
{
    private readonly VerticalStackLayout body = new() { Padding = new Thickness(20, 18, 20, 28), Spacing = 14 };
    private readonly HttpClient client = new()
    {
#if ANDROID
        BaseAddress = new Uri("http://10.0.2.2:5088/")
#else
        BaseAddress = new Uri("http://localhost:5088/")
#endif
    };
    private string activeFilter = "";

    public FavoritesPage()
    {
        Title = Ui.T("favorites");
        BackgroundColor = Color.FromArgb("#F7F9F8");
        FlowDirection = Ui.Direction;
        Content = new ScrollView { Content = body };
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        Refresh();
    }

    private void Refresh()
    {
        body.Clear();
        var allItems = DeviceFavorites.Read();
        var safeCount = allItems.Count(x => x.ListTag == FavoriteList.TagSafe);
        var uncertainCount = allItems.Count(x => x.ListTag == FavoriteList.TagUncertain);
        var visible = FavoriteList.Filter(allItems, activeFilter);

        // Top Header (matches Favori Ürünler mockup)
        var header = new Grid { ColumnDefinitions = [new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto)], ColumnSpacing = 10 };
        var titles = new VerticalStackLayout { Spacing = 2 };
        titles.Add(new Label { Text = Ui.T("favoritesTitle"), FontSize = 24, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#18241F") });
        titles.Add(new Label { Text = Ui.T("favoritesSubtitle"), FontSize = 13, TextColor = Color.FromArgb("#6B7B74") });
        header.Add(titles, 0, 0);

        var pills = new HorizontalStackLayout { Spacing = 8, VerticalOptions = LayoutOptions.Center };
        var bell = new Button
        {
            Text = "🔔",
            FontSize = 15,
            WidthRequest = 38,
            HeightRequest = 38,
            CornerRadius = 19,
            Padding = 0,
            BackgroundColor = Color.FromArgb("#EFF3F1"),
            TextColor = Color.FromArgb("#18241F")
        };
        bell.Clicked += async (_, _) => await Navigation.PushModalAsync(new NavigationPage(new CommunityPage(true)));
        pills.Add(bell);
        pills.Add(new Border
        {
            WidthRequest = 38,
            HeightRequest = 38,
            StrokeThickness = 0,
            BackgroundColor = Color.FromArgb("#DFF4E7"),
            StrokeShape = new RoundRectangle { CornerRadius = 19 },
            Content = new Label
            {
                Text = Ui.Language.ToUpperInvariant(),
                FontSize = 12,
                FontAttributes = FontAttributes.Bold,
                TextColor = Color.FromArgb("#0D7D3B"),
                HorizontalTextAlignment = TextAlignment.Center,
                VerticalTextAlignment = TextAlignment.Center
            }
        });
        header.Add(pills, 1, 0);
        body.Add(header);

        // Personal List Filter Chips (Tümü / Güvenli / Şüpheli)
        var filters = new HorizontalStackLayout { Spacing = 8 };
        filters.Add(FilterChip("", $"{Ui.T("favoritesFilterAll")} ({allItems.Count})"));
        filters.Add(FilterChip(FavoriteList.TagSafe, $"{Ui.T("favoritesFilterSafe")} ({safeCount})"));
        filters.Add(FilterChip(FavoriteList.TagUncertain, $"{Ui.T("favoritesFilterUncertain")} ({uncertainCount})"));
        body.Add(new ScrollView { Orientation = ScrollOrientation.Horizontal, HorizontalScrollBarVisibility = ScrollBarVisibility.Never, Content = filters });

        // Section Meta Bar
        var meta = new Grid { ColumnDefinitions = [new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star)], ColumnSpacing = 8 };
        meta.Add(new Label { Text = Ui.F("favoritesSavedHeader", visible.Count), FontSize = 12, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#5E7168"), VerticalTextAlignment = TextAlignment.Center }, 0, 0);
        meta.Add(new Label { Text = Ui.T("favoritesNotApprovalShort"), FontSize = 11, TextColor = Color.FromArgb("#7D8E86"), HorizontalTextAlignment = TextAlignment.End, VerticalTextAlignment = TextAlignment.Center }, 1, 0);
        body.Add(meta);

        if (allItems.Count == 0)
        {
            body.Add(EmptyCard(Ui.T("favoritesEmpty")));
        }
        else if (visible.Count == 0)
        {
            body.Add(EmptyCard(Ui.T("favoritesEmptyFiltered")));
        }
        else
        {
            foreach (var item in visible)
                body.Add(ProductCard(item));
        }

        if (allItems.Count > 0)
        {
            var clear = new Button
            {
                Text = Ui.T("clearFavorites"),
                BackgroundColor = Colors.White,
                TextColor = Color.FromArgb("#A62626"),
                BorderColor = Color.FromArgb("#F3BDBD"),
                BorderWidth = 1,
                CornerRadius = 12,
                FontSize = 13,
                Margin = new Thickness(0, 6, 0, 0)
            };
            clear.Clicked += async (_, _) =>
            {
                if (await DisplayAlertAsync(Ui.T("favorites"), "Bu cihazdaki tüm favoriler silinsin mi?", "Sil", Ui.T("cancel")))
                {
                    DeviceFavorites.Clear();
                    Refresh();
                }
            };
            body.Add(clear);
        }

        // Personal List Disclaimer Card
        body.Add(new Border
        {
            Padding = 14,
            BackgroundColor = Color.FromArgb("#FDF6DF"),
            Stroke = Color.FromArgb("#EAD89B"),
            StrokeThickness = 1,
            StrokeShape = new RoundRectangle { CornerRadius = 14 },
            Content = new Label { Text = Ui.T("favoritesPersonalListNote"), FontSize = 12, TextColor = Color.FromArgb("#7A5A17") }
        });
    }

    private Button FilterChip(string filterKey, string label)
    {
        var selected = activeFilter == filterKey;
        var button = new Button
        {
            Text = label,
            FontSize = 12,
            FontAttributes = selected ? FontAttributes.Bold : FontAttributes.None,
            CornerRadius = 18,
            Padding = new Thickness(14, 7),
            BackgroundColor = selected ? Color.FromArgb("#0EA84B") : Colors.White,
            TextColor = selected ? Colors.White : Color.FromArgb("#3D4F47"),
            BorderColor = selected ? Color.FromArgb("#0EA84B") : Color.FromArgb("#DFE7E2"),
            BorderWidth = 1
        };
        button.Clicked += (_, _) => { activeFilter = filterKey; Refresh(); };
        return button;
    }

    private static Border EmptyCard(string message) => new()
    {
        Padding = 20,
        BackgroundColor = Colors.White,
        Stroke = Color.FromArgb("#E5ECE8"),
        StrokeThickness = 1,
        StrokeShape = new RoundRectangle { CornerRadius = 16 },
        Content = new Label { Text = message, FontSize = 14, TextColor = Color.FromArgb("#6B7B74") }
    };

    private Border ProductCard(FavoriteItem item)
    {
        var isSafe = item.ListTag == FavoriteList.TagSafe;
        var iconBg = isSafe ? "#E8F7EE" : "#FDF6DF";
        var statusColor = isSafe ? "#0F8A43" : "#B5720C";
        var sourceName = item.Kind == "off" ? "Open Food Facts" : Ui.T("localCatalog");
        var statusLine = $"{Ui.T(isSafe ? "favoritesFilterSafe" : "favoritesFilterUncertain")} • {sourceName}";

        var row = new Grid
        {
            ColumnDefinitions =
            [
                new ColumnDefinition(new GridLength(46)),
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Auto)
            ],
            ColumnSpacing = 12
        };

        row.Add(new Border
        {
            WidthRequest = 46,
            HeightRequest = 46,
            StrokeThickness = 0,
            BackgroundColor = Color.FromArgb(iconBg),
            StrokeShape = new RoundRectangle { CornerRadius = 13 },
            VerticalOptions = LayoutOptions.Center,
            Content = new Label
            {
                Text = isSafe ? "✓" : "⚠",
                FontSize = 20,
                FontAttributes = FontAttributes.Bold,
                TextColor = Color.FromArgb(statusColor),
                HorizontalTextAlignment = TextAlignment.Center,
                VerticalTextAlignment = TextAlignment.Center
            }
        }, 0, 0);

        var info = new VerticalStackLayout { Spacing = 3, VerticalOptions = LayoutOptions.Center };
        info.Add(new Label { Text = item.Name, FontSize = 15, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#18241F"), LineBreakMode = LineBreakMode.TailTruncation, MaxLines = 2 });
        if (!string.IsNullOrWhiteSpace(item.Brand))
            info.Add(new Label { Text = item.Brand, FontSize = 12, TextColor = Color.FromArgb("#6B7B74"), LineBreakMode = LineBreakMode.TailTruncation });
        info.Add(new Label { Text = statusLine, FontSize = 12, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb(statusColor) });
        row.Add(info, 1, 0);

        var actions = new HorizontalStackLayout { Spacing = 4, VerticalOptions = LayoutOptions.Center };
        var switchBtn = new Button
        {
            Text = "⇄",
            FontSize = 15,
            WidthRequest = 34,
            HeightRequest = 34,
            CornerRadius = 10,
            Padding = 0,
            BackgroundColor = Color.FromArgb("#F2F6F4"),
            TextColor = Color.FromArgb("#3D4F47")
        };
        switchBtn.Clicked += (_, _) =>
        {
            DeviceFavorites.SetTag(item, isSafe ? FavoriteList.TagUncertain : FavoriteList.TagSafe);
            Refresh();
        };
        var deleteBtn = new Button
        {
            Text = "🗑",
            FontSize = 14,
            WidthRequest = 34,
            HeightRequest = 34,
            CornerRadius = 10,
            Padding = 0,
            BackgroundColor = Color.FromArgb("#F8F9F8"),
            TextColor = Color.FromArgb("#8C9993")
        };
        deleteBtn.Clicked += (_, _) => { DeviceFavorites.Remove(item); Refresh(); };
        actions.Add(switchBtn);
        actions.Add(deleteBtn);
        row.Add(actions, 2, 0);

        var card = new Border
        {
            Content = row,
            Padding = new Thickness(14, 14),
            BackgroundColor = Colors.White,
            Stroke = Color.FromArgb("#E5ECE8"),
            StrokeThickness = 1,
            StrokeShape = new RoundRectangle { CornerRadius = 16 }
        };

        var tap = new TapGestureRecognizer();
        tap.Tapped += async (_, _) => await Navigation.PushModalAsync(new NavigationPage(
            item.Kind == "off" ? new OffProductPage(item.Id, client) : new ProductDetailsPage(int.Parse(item.Id), client)));
        info.GestureRecognizers.Add(tap);

        return card;
    }
}
