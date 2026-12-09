using Microsoft.Maui.Controls.Shapes;
using Microsoft.Maui.Media;

namespace helalharam;

public sealed class QuestionCardsPage : ContentPage
{
    private readonly Picker language = new() { Title = Ui.T("questionCardsLanguage"), TextColor = Color.FromArgb("#18241F") };
    private readonly VerticalStackLayout cards = new() { Spacing = 12 };
    private readonly Label status = new() { FontSize = 13, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#0F8A43") };
    private CancellationTokenSource? speech;
    private Button? activeButton;
    private string? activeButtonLabel;
    private int generation;
    private bool visible;

    public QuestionCardsPage()
    {
        Title = Ui.T("questionCardsTitle");
        BackgroundColor = Color.FromArgb("#F7F9F8");
        FlowDirection = Ui.Direction;

        language.ItemsSource = QuestionCards.Languages.Select(x => x.Name).ToArray();
        language.SelectedIndex = Math.Max(0, QuestionCards.Languages.ToList().FindIndex(x => x.Code == Ui.Language));
        language.SelectedIndexChanged += (_, _) => { Stop(); Render(); };

        var stop = new Button
        {
            Text = "⏹ " + Ui.T("questionCardsStop"),
            BackgroundColor = Color.FromArgb("#FDECEC"),
            TextColor = Color.FromArgb("#B91C1C"),
            FontSize = 12,
            FontAttributes = FontAttributes.Bold,
            CornerRadius = 10,
            Padding = new Thickness(12, 6),
            HeightRequest = 36
        };
        stop.Clicked += (_, _) => { Stop(); status.TextColor = Color.FromArgb("#4B5C54"); status.Text = Ui.T("questionCardsStopped"); };

        // Pinned status + stop bar (always visible even when scrolled down!)
        var pinnedBar = new Grid
        {
            Padding = new Thickness(18, 10),
            BackgroundColor = Colors.White,
            ColumnDefinitions = [new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto)],
            ColumnSpacing = 10
        };
        status.VerticalTextAlignment = TextAlignment.Center;
        pinnedBar.Add(status, 0, 0);
        pinnedBar.Add(stop, 1, 0);

        var body = new VerticalStackLayout { Padding = new Thickness(18, 14, 18, 28), Spacing = 14 };
        body.Add(new Label { Text = Ui.T("questionCardsHeading"), FontSize = 23, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#18241F") });
        body.Add(new Label { Text = Ui.T("questionCardsDisclaimer"), FontSize = 13, TextColor = Color.FromArgb("#5E7168") });
        body.Add(new Border
        {
            Padding = new Thickness(14, 8),
            BackgroundColor = Colors.White,
            Stroke = Color.FromArgb("#E5ECE8"),
            StrokeThickness = 1,
            StrokeShape = new RoundRectangle { CornerRadius = 14 },
            Content = new VerticalStackLayout
            {
                Spacing = 4,
                Children =
                {
                    new Label { Text = Ui.T("questionCardsLanguage"), FontSize = 11, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#5E7168") },
                    language
                }
            }
        });
        body.Add(cards);
        body.Add(new Label { Text = Ui.T("questionCardsNote"), FontSize = 11, TextColor = Color.FromArgb("#7D8E86") });

        var layout = new Grid { RowDefinitions = [new RowDefinition(GridLength.Auto), new RowDefinition(GridLength.Star)] };
        layout.Add(pinnedBar, 0, 0);
        layout.Add(new ScrollView { Content = body }, 0, 1);
        Content = layout;

        ToolbarItems.Add(new ToolbarItem(Ui.T("close"), null, async () =>
        {
            Stop();
            if (Navigation.NavigationStack.Count > 1) await Navigation.PopAsync();
            else await Navigation.PopModalAsync();
        }));

        Render();
    }

    protected override void OnAppearing() { base.OnAppearing(); visible = true; }
    protected override void OnDisappearing() { visible = false; Stop(); base.OnDisappearing(); }

    private void Stop()
    {
        generation++;
        speech?.Cancel();
        ResetActiveButton();
    }

    private void ResetActiveButton()
    {
        if (activeButton is not null && activeButtonLabel is not null)
            activeButton.Text = activeButtonLabel;
        activeButton = null;
        activeButtonLabel = null;
    }

    private void Render()
    {
        cards.Clear();
        status.TextColor = Color.FromArgb("#4B5C54");
        status.Text = Ui.T("questionCardsPressToSpeak");
        if (language.SelectedIndex < 0) return;
        var selected = QuestionCards.Languages[language.SelectedIndex];
        foreach (var card in QuestionCards.Get(selected.Code))
        {
            var stack = new VerticalStackLayout { Spacing = 8 };
            var topRow = new Grid { ColumnDefinitions = [new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star)], ColumnSpacing = 8 };
            topRow.Add(new Label { Text = "?", FontSize = 18, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#D93838"), VerticalTextAlignment = TextAlignment.Start }, 0, 0);
            topRow.Add(new Label { Text = card.Turkish, FontSize = 13, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#5E7168") }, 1, 0);
            stack.Add(topRow);

            stack.Add(new Label
            {
                Text = card.Text,
                FontSize = 20,
                FontAttributes = FontAttributes.Bold,
                TextColor = Color.FromArgb("#18241F"),
                FlowDirection = selected.Direction == "rtl" ? FlowDirection.RightToLeft : FlowDirection.LeftToRight
            });

            var labelText = "🔊 " + Ui.F("questionCardsSpeak", selected.Name);
            var button = new Button
            {
                Text = labelText,
                BackgroundColor = Color.FromArgb("#E8F7EE"),
                TextColor = Color.FromArgb("#0F8A43"),
                FontAttributes = FontAttributes.Bold,
                FontSize = 13,
                CornerRadius = 12,
                Padding = new Thickness(14, 10)
            };
            var phrase = card.Text;
            var langCode = selected.Code;
            button.Clicked += async (_, _) => await SpeakAsync(phrase, langCode, button, labelText);
            stack.Add(button);

            cards.Add(new Border
            {
                Content = stack,
                Padding = 16,
                BackgroundColor = Colors.White,
                Stroke = Color.FromArgb("#E5ECE8"),
                StrokeThickness = 1,
                StrokeShape = new RoundRectangle { CornerRadius = 16 }
            });
        }
    }

    private async Task SpeakAsync(string text, string code, Button sourceButton, string originalLabel)
    {
        Stop();
        var version = generation;
        using var cts = new CancellationTokenSource();
        speech = cts;
        activeButton = sourceButton;
        activeButtonLabel = originalLabel;

        try
        {
            status.TextColor = Color.FromArgb("#1D5ED6");
            status.Text = Ui.T("questionCardsCheckingVoices");
            sourceButton.Text = "⏳ " + Ui.T("questionCardsCheckingVoices");

            var locales = (await TextToSpeech.Default.GetLocalesAsync())?.ToList() ?? [];
            // Samsung TTS engine sometimes needs a brief moment on first initialization to populate locales.
            if (locales.Count == 0 && visible && version == generation && !cts.IsCancellationRequested)
            {
                await Task.Delay(350, cts.Token);
                locales = (await TextToSpeech.Default.GetLocalesAsync())?.ToList() ?? [];
            }

            if (!visible || version != generation || cts.IsCancellationRequested) return;

            var matching = locales.Where(x => QuestionCards.NormalizeVoiceLanguage(x.Language) == code).ToList();
            // Prefer local/offline voice over network-only voice when multiple voices exist.
            var locale = matching.FirstOrDefault(x => !(x.Name ?? "").Contains("network", StringComparison.OrdinalIgnoreCase))
                ?? matching.FirstOrDefault();

            SpeechOptions options;
            if (locale is not null)
            {
                options = new SpeechOptions { Locale = locale, Volume = 1.0f, Pitch = 1.0f };
            }
            else if (code == QuestionCards.NormalizeVoiceLanguage(System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName))
            {
                // Fallback to system default TTS voice when device language matches the selected card language.
                options = new SpeechOptions { Volume = 1.0f, Pitch = 1.0f };
            }
            else
            {
                status.TextColor = Color.FromArgb("#B5720C");
                status.Text = Ui.T("questionCardsNoVoice");
                ResetActiveButton();
                return;
            }

            status.TextColor = Color.FromArgb("#0F8A43");
            status.Text = "🔊 " + Ui.T("questionCardsSpeaking");
            sourceButton.Text = "🔊 " + Ui.T("questionCardsSpeaking");

            await TextToSpeech.Default.SpeakAsync(text, options, cts.Token);

            if (visible && version == generation)
            {
                status.TextColor = Color.FromArgb("#0F8A43");
                status.Text = "✓ " + Ui.T("questionCardsDone");
            }
        }
        catch (OperationCanceledException) { }
        catch (Exception)
        {
            if (visible && version == generation)
            {
                status.TextColor = Color.FromArgb("#B91C1C");
                status.Text = Ui.T("questionCardsUnavailable");
            }
        }
        finally
        {
            if (ReferenceEquals(speech, cts))
            {
                speech = null;
                ResetActiveButton();
            }
        }
    }
}
