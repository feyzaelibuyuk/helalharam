using HelalRehber.Shared;
using Microsoft.Maui.Controls.Shapes;

namespace helalharam;

public sealed class ECodeGlossaryPage : ContentPage
{
    private readonly Entry searchEntry;
    private readonly VerticalStackLayout listLayout = new() { Spacing = 12 };
    private readonly Label countLabel = new() { FontSize = 13, TextColor = Color.FromArgb("#68766F") };
    private readonly Dictionary<string, Button> filterButtons = [];
    private string activeRisk = "";

    public ECodeGlossaryPage(string? initialQuery = null)
    {
        Title = Ui.T("ecodesPageTitle");
        BackgroundColor = Color.FromArgb("#F4F7F2");
        FlowDirection = Ui.Direction;
        ToolbarItems.Add(new ToolbarItem(Ui.T("close"), null, async () => await Navigation.PopModalAsync()));

        searchEntry = new Entry
        {
            Placeholder = Ui.T("ecodesSearchPlaceholder"),
            Text = initialQuery ?? "",
            ClearButtonVisibility = ClearButtonVisibility.WhileEditing,
            BackgroundColor = Colors.White,
            TextColor = Color.FromArgb("#20312C")
        };
        searchEntry.TextChanged += (_, _) => Refresh();

        var filterGrid = new FlexLayout
        {
            Wrap = Microsoft.Maui.Layouts.FlexWrap.Wrap,
            JustifyContent = Microsoft.Maui.Layouts.FlexJustify.Start,
            AlignItems = Microsoft.Maui.Layouts.FlexAlignItems.Center
        };
        AddFilter(filterGrid, "", Ui.T("ecodesFilterAll"));
        AddFilter(filterGrid, ECodeCatalog.RiskRestricted, Ui.T("ecodesFilterRestricted"));
        AddFilter(filterGrid, ECodeCatalog.RiskUncertain, Ui.T("ecodesFilterUncertain"));
        AddFilter(filterGrid, ECodeCatalog.RiskLow, Ui.T("ecodesFilterLow"));

        var root = new VerticalStackLayout { Padding = 20, Spacing = 14 };
        root.Add(new Label { Text = Ui.T("ecodesHeading"), FontSize = 24, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#166456") });
        root.Add(new Label { Text = Ui.T("ecodesOfflineNote"), FontSize = 12, TextColor = Color.FromArgb("#557667"), FontAttributes = FontAttributes.Bold });
        root.Add(new Label { Text = Ui.T("ecodesIntro"), FontSize = 14, TextColor = Color.FromArgb("#243B35") });
        root.Add(new Border
        {
            Content = searchEntry,
            Padding = new Thickness(10, 4),
            BackgroundColor = Colors.White,
            Stroke = Color.FromArgb("#DFE7DF"),
            StrokeThickness = 1,
            StrokeShape = new RoundRectangle { CornerRadius = 12 }
        });
        root.Add(filterGrid);
        root.Add(countLabel);
        root.Add(listLayout);
        root.Add(new Border
        {
            Padding = 14,
            BackgroundColor = Color.FromArgb("#FBF7EE"),
            Stroke = Color.FromArgb("#EBDFCB"),
            StrokeThickness = 1,
            StrokeShape = new RoundRectangle { CornerRadius = 12 },
            Content = new Label { Text = Ui.T("ecodesDisclaimer"), FontSize = 12, TextColor = Color.FromArgb("#745A38") }
        });

        Content = new ScrollView { Content = root };
        UpdateFilterStyles();
        Refresh();
    }

    private void AddFilter(FlexLayout container, string riskKey, string label)
    {
        var button = new Button
        {
            Text = label,
            FontSize = 12,
            CornerRadius = 16,
            Padding = new Thickness(12, 6),
            Margin = new Thickness(0, 0, 8, 8)
        };
        button.Clicked += (_, _) =>
        {
            activeRisk = riskKey;
            UpdateFilterStyles();
            Refresh();
        };
        filterButtons[riskKey] = button;
        container.Add(button);
    }

    private void UpdateFilterStyles()
    {
        foreach (var (key, button) in filterButtons)
        {
            var selected = key == activeRisk;
            button.BackgroundColor = selected ? Color.FromArgb("#166456") : Colors.White;
            button.TextColor = selected ? Colors.White : Color.FromArgb("#243B35");
            button.BorderColor = selected ? Color.FromArgb("#166456") : Color.FromArgb("#CFDCD3");
            button.BorderWidth = 1;
        }
    }

    private void Refresh()
    {
        listLayout.Clear();
        var items = ECodeCatalog.Search(searchEntry.Text, activeRisk);
        countLabel.Text = Ui.F("ecodesCount", items.Count);

        if (items.Count == 0)
        {
            listLayout.Add(new Border
            {
                Padding = 16,
                BackgroundColor = Colors.White,
                Stroke = Color.FromArgb("#E7E9E3"),
                StrokeShape = new RoundRectangle { CornerRadius = 14 },
                Content = new Label { Text = Ui.T("ecodesEmpty"), FontSize = 14, TextColor = Color.FromArgb("#68766F") }
            });
            return;
        }

        foreach (var item in items)
            listLayout.Add(BuildCard(item));
    }

    private Border BuildCard(ECodeEntry item)
    {
        var (badgeBg, badgeFg, badgeText, accent) = item.RiskLevel switch
        {
            ECodeCatalog.RiskRestricted => ("#FDECEC", "#A62626", Ui.T("ecodesFilterRestricted"), "#D64545"),
            ECodeCatalog.RiskLow => ("#E9F7EF", "#1D6B43", Ui.T("ecodesFilterLow"), "#2E8B57"),
            _ => ("#FBF2E5", "#9B6C37", Ui.T("ecodesFilterUncertain"), "#C98548")
        };

        var header = new Grid { ColumnDefinitions = [new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star)], ColumnSpacing = 8 };
        header.Add(new Border
        {
            Padding = new Thickness(10, 5),
            BackgroundColor = Color.FromArgb("#1E4B3D"),
            StrokeThickness = 0,
            StrokeShape = new RoundRectangle { CornerRadius = 8 },
            Content = new Label { Text = item.Code, TextColor = Colors.White, FontSize = 14, FontAttributes = FontAttributes.Bold }
        }, 0, 0);
        header.Add(new Border
        {
            Padding = new Thickness(10, 5),
            BackgroundColor = Color.FromArgb(badgeBg),
            Stroke = Color.FromArgb(accent),
            StrokeThickness = 1,
            HorizontalOptions = LayoutOptions.End,
            StrokeShape = new RoundRectangle { CornerRadius = 14 },
            Content = new Label { Text = badgeText, TextColor = Color.FromArgb(badgeFg), FontSize = 11, FontAttributes = FontAttributes.Bold }
        }, 1, 0);

        var cardContent = new VerticalStackLayout { Spacing = 6 };
        cardContent.Add(header);
        cardContent.Add(new Label { Text = item.Category, FontSize = 11, TextColor = Color.FromArgb("#71867B"), FontAttributes = FontAttributes.Bold });
        cardContent.Add(new Label { Text = item.Name, FontSize = 17, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#1D342C") });
        cardContent.Add(new Label { Text = item.AltNames, FontSize = 12, TextColor = Color.FromArgb("#68766F") });
        cardContent.Add(new Label { Text = $"{Ui.T("ecodesOrigin")}: {item.OriginSummary}", FontSize = 13, TextColor = Color.FromArgb("#243B35") });
        cardContent.Add(new Label { Text = $"{Ui.T("ecodesHalalNote")}: {item.HalalNote}", FontSize = 13, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb(badgeFg) });
        cardContent.Add(new Label { Text = $"{Ui.T("ecodesCommonProducts")}: {item.CommonProducts}", FontSize = 12, TextColor = Color.FromArgb("#5D6B64") });

        var sourceButton = new Button
        {
            Text = $"{item.SourceTitle} ↗",
            BackgroundColor = Color.FromArgb("#F0F5EF"),
            TextColor = Color.FromArgb("#166456"),
            FontSize = 12,
            CornerRadius = 10,
            Padding = new Thickness(10, 6)
        };
        sourceButton.Clicked += async (_, _) =>
        {
            if (Uri.TryCreate(item.SourceUrl, UriKind.Absolute, out var uri))
            {
                try { await Launcher.Default.OpenAsync(uri); }
                catch (Exception ex) when (ex is InvalidOperationException or FeatureNotSupportedException)
                { await DisplayAlertAsync(Ui.T("sourceTitle"), Ui.T("linkCouldNotOpen"), Ui.T("ok")); }
            }
        };
        cardContent.Add(sourceButton);

        return new Border
        {
            Content = cardContent,
            Padding = 16,
            BackgroundColor = Colors.White,
            Stroke = Color.FromArgb(accent),
            StrokeThickness = 1.2,
            StrokeShape = new RoundRectangle { CornerRadius = 16 }
        };
    }
}
