using HelalRehber.Shared;
using Microsoft.Maui.Controls.Shapes;

namespace helalharam;

internal static class DeviceFoodPreferences
{
    public const string Key = "food-preferences-v1";
    private static long revision;
    public static long Revision => Interlocked.Read(ref revision);
    public static void Changed() => Interlocked.Increment(ref revision);

    public static async Task AppendAsync(Page page, VerticalStackLayout body, string? text, string? language, string[]? allergens = null, string[]? traces = null)
    {
        var panel = new VerticalStackLayout { Spacing = 10, FlowDirection = Ui.Direction };
        body.Add(panel);
        long displayedRevision = -1;
        var generation = 0;

        async Task RefreshAsync()
        {
            var currentGeneration = ++generation;
            var currentRevision = Revision;
            panel.Clear();
            panel.Add(new Border
            {
                Padding = 14,
                BackgroundColor = Colors.White,
                Stroke = Color.FromArgb("#E5ECE8"),
                StrokeThickness = 1,
                StrokeShape = new RoundRectangle { CornerRadius = 16 },
                Content = new VerticalStackLayout
                {
                    Spacing = 4,
                    Children =
                    {
                        new Label { Text = Ui.T("allergenSafeNote"), FontSize = 15, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#18241F") },
                        new Label { Text = "Güncel tercihler kontrol ediliyor…", FontSize = 13, TextColor = Color.FromArgb("#6B7B74") }
                    }
                }
            });

            FoodPreferenceResult? result = null;
            string? failure = null;
            try
            {
                var preferences = FoodPreferenceRules.Read(await SecureStorage.Default.GetAsync(Key));
                result = FoodPreferenceRules.Evaluate(preferences, text, language, allergens, traces);
            }
            catch (Exception)
            {
                failure = "Cihazdaki kişisel tercihler okunamadı; kişisel kontrol uygulanamadı. Tercihler ekranını kontrol edin.";
            }

            if (panel.Parent is null || generation != currentGeneration) return;
            if (currentRevision != Revision) { await RefreshAsync(); return; }

            panel.Clear();
            var hasMatches = result is not null && result.Findings.Count > 0;
            var cardBg = hasMatches ? "#FFF5F5" : "#FFFFFF";
            var cardStroke = hasMatches ? "#E05252" : "#E5ECE8";
            var titleColor = hasMatches ? "#B91C1C" : "#18241F";

            var cardContent = new VerticalStackLayout { Spacing = 10 };
            var topRow = new Grid { ColumnDefinitions = [new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star)], ColumnSpacing = 10 };
            topRow.Add(new Border
            {
                WidthRequest = 34,
                HeightRequest = 34,
                StrokeThickness = 0,
                BackgroundColor = Color.FromArgb(hasMatches ? "#FDE2E2" : "#E8F7EE"),
                StrokeShape = new RoundRectangle { CornerRadius = 17 },
                Content = new Label
                {
                    Text = hasMatches ? "!" : "ⓘ",
                    FontSize = 17,
                    FontAttributes = FontAttributes.Bold,
                    TextColor = Color.FromArgb(hasMatches ? "#B91C1C" : "#0F8A43"),
                    HorizontalTextAlignment = TextAlignment.Center,
                    VerticalTextAlignment = TextAlignment.Center
                }
            }, 0, 0);
            topRow.Add(new Label
            {
                Text = hasMatches ? Ui.F("allergenAlertBanner", result!.Findings.Count) : Ui.T("allergenSafeNote"),
                FontSize = 16,
                FontAttributes = FontAttributes.Bold,
                TextColor = Color.FromArgb(titleColor),
                VerticalTextAlignment = TextAlignment.Center
            }, 1, 0);
            cardContent.Add(topRow);

            if (result is not null)
            {
                cardContent.Add(new Label
                {
                    Text = result.Summary,
                    FontSize = 13,
                    FontAttributes = hasMatches ? FontAttributes.Bold : FontAttributes.None,
                    TextColor = Color.FromArgb(hasMatches ? "#991B1B" : "#3D4F47")
                });
                foreach (var finding in result.Findings)
                {
                    cardContent.Add(new Border
                    {
                        Padding = new Thickness(12, 10),
                        BackgroundColor = Color.FromArgb("#FFF0DD"),
                        Stroke = Color.FromArgb("#F0B46E"),
                        StrokeThickness = 1,
                        StrokeShape = new RoundRectangle { CornerRadius = 12 },
                        Content = new VerticalStackLayout
                        {
                            Spacing = 3,
                            Children =
                            {
                                new Label { Text = $"⚠ {finding.Item} · {finding.Context}", FontSize = 13, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#9A3412") },
                                new Label { Text = finding.Match, FontSize = 12, TextColor = Color.FromArgb("#7C2D12") }
                            }
                        }
                    });
                }
                cardContent.Add(new Label { Text = result.Coverage, FontSize = 11, TextColor = Color.FromArgb("#6B7B74") });
            }
            else
            {
                cardContent.Add(new Label { Text = failure, FontSize = 13, TextColor = Color.FromArgb("#B91C1C") });
            }

            cardContent.Add(new Label { Text = FoodPreferenceRules.Limits, FontSize = 11, TextColor = Color.FromArgb("#7D8E86") });
            var edit = new Button
            {
                Text = Ui.T("profileAllergenSettings"),
                BackgroundColor = Color.FromArgb(hasMatches ? "#B91C1C" : "#EFF5F1"),
                TextColor = hasMatches ? Colors.White : Color.FromArgb("#0F8A43"),
                FontSize = 13,
                FontAttributes = FontAttributes.Bold,
                CornerRadius = 10,
                Padding = new Thickness(12, 8)
            };
            edit.Clicked += async (_, _) => await page.Navigation.PushAsync(new FoodPreferencesPage());
            cardContent.Add(edit);

            panel.Add(new Border
            {
                Padding = 15,
                BackgroundColor = Color.FromArgb(cardBg),
                Stroke = Color.FromArgb(cardStroke),
                StrokeThickness = hasMatches ? 1.5 : 1,
                StrokeShape = new RoundRectangle { CornerRadius = 16 },
                Content = cardContent
            });

            displayedRevision = result is null ? -1 : currentRevision;
        }

        EventHandler appearing = async (_, _) => { if (panel.Parent is not null && displayedRevision != Revision) await RefreshAsync(); };
        page.Appearing += appearing;
        panel.ParentChanged += (_, _) => { if (panel.Parent is null) { generation++; page.Appearing -= appearing; } };
        await RefreshAsync();
    }
}
