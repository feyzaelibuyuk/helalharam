using System.Net.Http.Json;
using HelalRehber.Shared;
using Microsoft.Maui.Controls.Shapes;

namespace helalharam;

public sealed class OcrPage : ContentPage
{
    private readonly Image preview = new() { HeightRequest = 180, Aspect = Aspect.AspectFit, IsVisible = false };
    private readonly Editor text = new() { Placeholder = Ui.T("ocrEditor"), HeightRequest = 180, MaxLength = 12000, BackgroundColor = Color.FromArgb("#F5F7F6"), TextColor = Color.FromArgb("#18241F") };
    private readonly Picker mode = new() { Title = Ui.T("photoType"), ItemsSource = new[] { Ui.T("packageIngredients"), Ui.T("restaurantMenu") }, SelectedIndex = 0, TextColor = Color.FromArgb("#18241F") };
    private readonly Picker script = new() { Title = Ui.T("ocrModel"), ItemsSource = ScriptOcr.Scripts.Select(x => Ui.T("script_" + x.Code)).ToArray(), SelectedIndex = 0, TextColor = Color.FromArgb("#18241F") };
    private readonly Picker language = new() { Title = Ui.T("textLanguage"), ItemsSource = new[] { "Türkçe", "English", "Français", "Deutsch", "Italiano", "Español", "中文", "日本語", "한국어", "हिन्दी", "العربية", "Русский", "Other / bilinmiyor" }, SelectedIndex = 0, TextColor = Color.FromArgb("#18241F") };
    private readonly CheckBox reviewed = new() { Color = Color.FromArgb("#0EA84B") };
    private readonly CheckBox contrast = new() { Color = Color.FromArgb("#0EA84B") };
    private readonly Label status = new() { Text = Ui.T("photoHint"), FontSize = 13, TextColor = Color.FromArgb("#4B5C54") };
    private readonly VerticalStackLayout results = new() { Spacing = 12 };
    private readonly Button capture = new() { Text = "📷 " + Ui.T("capture"), BackgroundColor = Color.FromArgb("#0EA84B"), TextColor = Colors.White, FontAttributes = FontAttributes.Bold, FontSize = 15, CornerRadius = 14, Padding = new Thickness(16, 13) };
    private readonly Button pick = new() { Text = "🖼 " + Ui.T("pickPhoto"), BackgroundColor = Colors.White, TextColor = Color.FromArgb("#18241F"), BorderColor = Color.FromArgb("#DFE7E2"), BorderWidth = 1, FontAttributes = FontAttributes.Bold, FontSize = 14, CornerRadius = 14, Padding = new Thickness(16, 12) };
    private readonly Button analyze = new() { Text = Ui.T("useReviewed"), BackgroundColor = Color.FromArgb("#0EA84B"), TextColor = Colors.White, FontAttributes = FontAttributes.Bold, FontSize = 14, CornerRadius = 12, Padding = new Thickness(14, 12) };
    private readonly Label step1Label = new() { Text = Ui.T("ocrStep1"), FontSize = 12, FontAttributes = FontAttributes.Bold };
    private readonly Label step2Label = new() { Text = Ui.T("ocrStep2"), FontSize = 12 };
    private readonly Label step3Label = new() { Text = Ui.T("ocrStep3"), FontSize = 12 };
    private readonly HttpClient client = ApiConfig.CreateClient();
    private CancellationTokenSource lifetime = new();
    private bool busy;
    private bool visible;
    private string Language => new[] { "tr", "en", "fr", "de", "it", "es", "zh", "ja", "ko", "hi", "ar", "ru", "other" }[Math.Max(0, language.SelectedIndex)];

    public OcrPage(int selectedMode = 0)
    {
        FlowDirection = Ui.Direction;
        Title = Ui.T("ocrTitle");
        BackgroundColor = Color.FromArgb("#F2F6F3");
        mode.SelectedIndex = selectedMode;

        var stack = new VerticalStackLayout { Padding = new Thickness(18, 16, 18, 28), Spacing = 15, FlowDirection = Ui.Direction, MaximumWidthRequest = 760, HorizontalOptions = LayoutOptions.Center };

        // 3-Step Stepper (matches Etiket Fotoğrafı / OCR mockup!)
        var stepper = new Grid
        {
            ColumnDefinitions =
            [
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Auto),
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Auto),
                new ColumnDefinition(GridLength.Star)
            ],
            ColumnSpacing = 4
        };
        step1Label.HorizontalTextAlignment = TextAlignment.Center;
        step2Label.HorizontalTextAlignment = TextAlignment.Center;
        step3Label.HorizontalTextAlignment = TextAlignment.Center;
        stepper.Add(step1Label, 0, 0);
        stepper.Add(new Label { Text = "→", TextColor = Color.FromArgb("#94A39C"), FontSize = 12 }, 1, 0);
        stepper.Add(step2Label, 2, 0);
        stepper.Add(new Label { Text = "→", TextColor = Color.FromArgb("#94A39C"), FontSize = 12 }, 3, 0);
        stepper.Add(step3Label, 4, 0);
        stack.Add(stepper);
        HighlightStep(1);

        // Dark Guidance Hero Card (matches Etiket Fotoğrafı / OCR mockup!)
        var darkContent = new VerticalStackLayout { Spacing = 8, HorizontalOptions = LayoutOptions.Center };
        darkContent.Add(new Label { Text = "📷", FontSize = 32, HorizontalTextAlignment = TextAlignment.Center, TextColor = Color.FromArgb("#12C65E") });
        darkContent.Add(new Label { Text = Ui.T("ocrDarkGuideTitle"), FontSize = 17, FontAttributes = FontAttributes.Bold, TextColor = Colors.White, HorizontalTextAlignment = TextAlignment.Center });
        darkContent.Add(new Label { Text = Ui.T("ocrDarkGuideBody"), FontSize = 12, TextColor = Color.FromArgb("#CBD5E1"), HorizontalTextAlignment = TextAlignment.Center });
#if ANDROID
        var contrastRow = new HorizontalStackLayout { Spacing = 6, HorizontalOptions = LayoutOptions.Center };
        contrastRow.Add(contrast);
        contrastRow.Add(new Label { Text = Ui.T("ocrContrast"), TextColor = Colors.White, FontSize = 12, VerticalTextAlignment = TextAlignment.Center });
        darkContent.Add(new Border
        {
            Padding = new Thickness(12, 4),
            BackgroundColor = Color.FromArgb("#334155"),
            StrokeThickness = 0,
            HorizontalOptions = LayoutOptions.Center,
            StrokeShape = new RoundRectangle { CornerRadius = 12 },
            Content = contrastRow
        });
#endif
        stack.Add(new Border
        {
            Padding = new Thickness(18, 20),
            BackgroundColor = Color.FromArgb("#1F2A33"),
            StrokeThickness = 0,
            StrokeShape = new RoundRectangle { CornerRadius = 18 },
            Content = darkContent
        });

        // Primary Green Capture & Secondary Gallery Buttons
        stack.Add(capture);
        stack.Add(pick);
        stack.Add(status);
        stack.Add(preview);

        // Step 2 Card: Mode, Script, Text Verification & Language
        var verifyStack = new VerticalStackLayout { Spacing = 10 };
        verifyStack.Add(new Label { Text = Ui.T("ocrStep2").ToUpperInvariant(), FontSize = 12, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#5E7168") });
        verifyStack.Add(mode);
        verifyStack.Add(script);
        verifyStack.Add(new Border
        {
            Padding = 8,
            BackgroundColor = Color.FromArgb("#F5F7F6"),
            Stroke = Color.FromArgb("#E5ECE8"),
            StrokeThickness = 1,
            StrokeShape = new RoundRectangle { CornerRadius = 12 },
            Content = text
        });
        verifyStack.Add(new Label { Text = Ui.T("actualLanguage"), FontSize = 12, TextColor = Color.FromArgb("#5E7168") });
        verifyStack.Add(language);
        verifyStack.Add(new Label { Text = Ui.T("ocrCoverage"), FontSize = 11, TextColor = Color.FromArgb("#6B7B74") });
        var confirm = new Grid { ColumnDefinitions = [new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star)], ColumnSpacing = 8 };
        confirm.Add(reviewed, 0, 0);
        confirm.Add(new Label { Text = Ui.T("reviewed"), FontSize = 13, TextColor = Color.FromArgb("#18241F"), VerticalOptions = LayoutOptions.Center, LineBreakMode = LineBreakMode.WordWrap }, 1, 0);
        verifyStack.Add(confirm);
        verifyStack.Add(analyze);

        var translate = new Button
        {
            Text = "🌐 " + Ui.T("ocrTranslateButton"),
            BackgroundColor = Color.FromArgb("#EAF2FD"),
            TextColor = Color.FromArgb("#1D5ED6"),
            FontAttributes = FontAttributes.Bold,
            FontSize = 13,
            CornerRadius = 12,
            Padding = new Thickness(12, 10)
        };
        translate.Clicked += async (_, _) =>
        {
            if (busy) return;
            await Navigation.PushAsync(new TranslationPage(text.Text ?? "", Language == "other" ? "auto" : Language, mode.SelectedIndex));
        };
        verifyStack.Add(translate);

        stack.Add(new Border
        {
            Padding = 16,
            BackgroundColor = Colors.White,
            Stroke = Color.FromArgb("#E5ECE8"),
            StrokeThickness = 1,
            StrokeShape = new RoundRectangle { CornerRadius = 16 },
            Content = verifyStack
        });

        stack.Add(results);
        stack.Add(new Label { Text = Ui.T("ocrPrivacy"), FontSize = 11, TextColor = Color.FromArgb("#7D8E86"), HorizontalTextAlignment = TextAlignment.Center });

        Content = new ScrollView { Content = stack };
        ToolbarItems.Add(new ToolbarItem(Ui.T("close"), null, async () =>
        {
            if (Navigation.NavigationStack.Count > 1) await Navigation.PopAsync();
            else await Navigation.PopModalAsync();
        }));

        capture.Clicked += async (_, _) => await ReadPhotoAsync(true);
        pick.Clicked += async (_, _) => await ReadPhotoAsync(false);
        analyze.Clicked += async (_, _) => await AnalyzeAsync();
        contrast.CheckedChanged += (_, _) => ResetReview();
        text.TextChanged += (_, _) => { ResetReview(); if (!string.IsNullOrWhiteSpace(text.Text)) HighlightStep(2); };
        language.SelectedIndexChanged += (_, _) => ResetReview();
        script.SelectedIndexChanged += (_, _) => ResetReview();
        mode.SelectedIndexChanged += (_, _) => ResetReview();
    }

    private void HighlightStep(int step)
    {
        var active = Color.FromArgb("#0EA84B");
        var inactive = Color.FromArgb("#6B7B74");
        step1Label.TextColor = step == 1 ? active : inactive;
        step1Label.FontAttributes = step == 1 ? FontAttributes.Bold : FontAttributes.None;
        step2Label.TextColor = step == 2 ? active : inactive;
        step2Label.FontAttributes = step == 2 ? FontAttributes.Bold : FontAttributes.None;
        step3Label.TextColor = step == 3 ? active : inactive;
        step3Label.FontAttributes = step == 3 ? FontAttributes.Bold : FontAttributes.None;
    }

    private void ResetReview() { reviewed.IsChecked = false; results.Clear(); }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        visible = true;
        if (lifetime.IsCancellationRequested) { lifetime.Dispose(); lifetime = new(); }
    }

    protected override void OnDisappearing()
    {
        visible = false;
        lifetime.Cancel();
        base.OnDisappearing();
    }

    private void SetBusy(bool value)
    {
        busy = value;
        capture.IsEnabled = pick.IsEnabled = analyze.IsEnabled = !value;
        text.IsEnabled = mode.IsEnabled = language.IsEnabled = script.IsEnabled = reviewed.IsEnabled = contrast.IsEnabled = !value;
    }

    private async Task ReadPhotoAsync(bool useCamera)
    {
        if (busy) return;
        var scriptCode = ScriptOcr.Scripts[Math.Max(0, script.SelectedIndex)].Code;
        if (scriptCode == "unsupported") { status.Text = Ui.T("unsupportedScript"); return; }
        var token = lifetime.Token;
        var useContrast = contrast.IsChecked;
        SetBusy(true);
        ResetReview();
        try
        {
            if (useCamera && !MediaPicker.Default.IsCaptureSupported)
            { status.Text = Ui.T("ocrCameraUnavailable"); return; }
            FileResult? photo;
            if (useCamera)
                photo = await MediaPicker.Default.CapturePhotoAsync(new MediaPickerOptions { Title = Ui.T("ocrCameraTitle") });
            else
            {
                var photos = await MediaPicker.Default.PickPhotosAsync(new MediaPickerOptions { Title = Ui.T("ocrPhotoPickerTitle"), SelectionLimit = 1 });
                photo = photos.FirstOrDefault();
            }
            if (photo is null) { status.Text = Ui.T("photoCancelled"); return; }
            if (!visible) return;
            token = lifetime.Token;
            status.Text = Ui.T("reading");
            var data = await OcrImage.ReadAsync(photo, token);
            var ocrData = useContrast ? await OcrImage.EnhanceContrastAsync(data, token) : data;
            var recognized = await ScriptOcr.ReadAsync(ocrData, scriptCode, token);
            token.ThrowIfCancellationRequested();
            if (string.IsNullOrWhiteSpace(recognized))
            { status.Text = Ui.T("readFailed") + "\n" + Ui.T("ocrPreviousKept"); return; }
            if (recognized.Length > 12000)
            { status.Text = Ui.T("ocrTextTooLong") + " " + Ui.T("ocrPreviousKept"); return; }
            preview.Source = ImageSource.FromStream(() => new MemoryStream(data, writable: false));
            preview.IsVisible = true;
            text.Text = recognized;
            // OCR metninin dilini otomatik tahmin et (örn: İngilizce menüde otomatik English seçilir)
            var guessedLang = MenuAnalyzer.GuessLanguageIndex(recognized);
            if (guessedLang >= 0 && guessedLang < language.ItemsSource.Count)
                language.SelectedIndex = guessedLang;
            HighlightStep(2);
            status.Text = Ui.T("readDone") + (useContrast ? "\n" + Ui.T("ocrContrastUsed") : "");
        }
        catch (OperationCanceledException) { }
        catch (PermissionException) { status.Text = Ui.T("permission"); }
        catch (NotSupportedException ex) { status.Text = ex.Message; }
        catch (InvalidDataException ex) { if (visible) status.Text = ex.Message + "\n" + Ui.T("ocrPreviousKept"); }
        catch (Exception) { if (visible) status.Text = Ui.T("photoFailed") + "\n" + Ui.T("ocrPreviousKept"); }
        finally { SetBusy(false); }
    }

    private async Task AnalyzeAsync()
    {
        if (busy) return;
        results.Clear();
        if (string.IsNullOrWhiteSpace(text.Text)) { status.Text = Ui.T("textRequired"); return; }
        if (!reviewed.IsChecked) { status.Text = Ui.T("reviewRequired"); return; }
        HighlightStep(3);

        if (mode.SelectedIndex == 1)
        {
            SetBusy(true);
            try
            {
                // 1. ÖNCE HELAL / HARAM / ŞÜPHELİ MENÜ ANALİZİ (EN ÜSTTE VE BELİRGİN!)
                var menuAnalysis = MenuAnalyzer.Analyze(text.Text);
                AppendMenuAnalysisCards(results, menuAnalysis);

                // 2. SONRA KİŞİSEL ALERJEN & DİYET UYARILARI
                await DeviceFoodPreferences.AppendAsync(this, results, text.Text, Language);
                lifetime.Token.ThrowIfCancellationRequested();

                // 3. İŞLETMEYE SORULACAK SORULAR + 10 DİLDE SESLENDİRME KARTI
                var qStack = new VerticalStackLayout { Spacing = 10 };
                qStack.Add(new Label { Text = "💬 İŞLETMEYE NE SORAYIM?", FontSize = 13, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#0A7A3A") });
                qStack.Add(new Label { Text = Ui.T("menuQuestionsTurkishNote"), FontSize = 12, TextColor = Color.FromArgb("#6B7B74") });
                qStack.Add(new Label { Text = MenuQuestions.Prepare(text.Text, Language), FontSize = 14, LineHeight = 1.4, TextColor = Color.FromArgb("#15241E") });
                var cardsButton = new Button
                {
                    Text = "🔊 " + Ui.T("ocrQuestionCardsButton"),
                    BackgroundColor = Color.FromArgb("#0EA84B"),
                    TextColor = Colors.White,
                    FontAttributes = FontAttributes.Bold,
                    FontSize = 14,
                    CornerRadius = 12,
                    Padding = new Thickness(14, 12)
                };
                cardsButton.Clicked += async (_, _) => await Navigation.PushAsync(new QuestionCardsPage());
                qStack.Add(cardsButton);
                results.Add(new Border
                {
                    Padding = 18,
                    BackgroundColor = Colors.White,
                    StrokeThickness = 0,
                    StrokeShape = new RoundRectangle { CornerRadius = 20 },
                    Shadow = new Shadow { Brush = Color.FromArgb("#0D291C"), Offset = new Point(0, 4), Radius = 12, Opacity = 0.08f },
                    Content = qStack
                });
                status.Text = menuAnalysis.Restricted.Count > 0
                    ? $"⛔ Menüde {menuAnalysis.Restricted.Count} haram/kısıtlı ifade tespit edildi!"
                    : menuAnalysis.Uncertain.Count > 0
                        ? $"⚠ Menüde {menuAnalysis.Uncertain.Count} şüpheli/sorulması gereken satır bulundu."
                        : Ui.T("ocrQuestionsReady");
            }
            catch (OperationCanceledException) { }
            finally { SetBusy(false); }
            return;
        }

        var token = lifetime.Token;
        SetBusy(true);
        try
        {
            // Paketli üründe de ÖNCE Helal/Haram içerik analizi, SONRA kişisel alerjenler!
            using var response = await client.PostAsJsonAsync("api/ingredients/assess", new { Ingredients = text.Text, Language }, token);
            response.EnsureSuccessStatusCode();
            var assessment = await response.Content.ReadFromJsonAsync<Assessment>(cancellationToken: token);
            token.ThrowIfCancellationRequested();
            if (assessment is null) throw new InvalidDataException();
            status.Text = assessment.Status;

            var lower = assessment.Status.ToLowerInvariant();
            var (bg, stroke, fg, icon) = lower.Contains("uygun değil") || lower.Contains("kısıtlı")
                ? ("#FDECEC", "#F3BDBD", "#B91C1C", "⛔")
                : lower.Contains("risk bulunmadı")
                    ? ("#E8F7EE", "#B7DFC7", "#0F8A43", "✓")
                    : ("#FDF6DF", "#EAD89B", "#B5720C", "⚠");

            results.Add(new Border
            {
                Padding = 16,
                BackgroundColor = Color.FromArgb(bg),
                Stroke = Color.FromArgb(stroke),
                StrokeThickness = 1.5,
                StrokeShape = new RoundRectangle { CornerRadius = 18 },
                Content = new VerticalStackLayout
                {
                    Spacing = 6,
                    Children =
                    {
                        new Label { Text = $"{icon} {assessment.Status}", FontSize = 17, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb(fg) },
                        new Label { Text = assessment.Summary, FontSize = 13, TextColor = Color.FromArgb("#243B35") },
                        new Label { Text = assessment.Coverage, FontSize = 11, TextColor = Color.FromArgb("#5E7168") }
                    }
                }
            });

            foreach (var finding in assessment.Findings ?? [])
            {
                var isRestricted = finding.Severity == "restricted";
                results.Add(new Border
                {
                    Padding = 15,
                    BackgroundColor = Colors.White,
                    Stroke = Color.FromArgb(isRestricted ? "#F3BDBD" : "#E5ECE8"),
                    StrokeThickness = isRestricted ? 1.5 : 1,
                    StrokeShape = new RoundRectangle { CornerRadius = 16 },
                    Content = new VerticalStackLayout
                    {
                        Spacing = 5,
                        Children =
                        {
                            new Label
                            {
                                Text = (isRestricted ? "⛔ HARAM / KISITLI · " : "⚠ ŞÜPHELİ · ") + $"{finding.Ingredient} ({finding.MatchedText})",
                                FontSize = 14,
                                FontAttributes = FontAttributes.Bold,
                                TextColor = Color.FromArgb(isRestricted ? "#B91C1C" : "#9A5B0E")
                            },
                            new Label { Text = finding.Reason, FontSize = 13, TextColor = Color.FromArgb("#4B5C54") },
                            new Label { Text = $"{Ui.T("ocrSourceLabel")}: {finding.SourceTitle}", FontSize = 11, TextColor = Color.FromArgb("#0F8A43") }
                        }
                    }
                });
            }

            // Kişisel alerjenler Helal/Haram bulgularının hemen altında
            await DeviceFoodPreferences.AppendAsync(this, results, text.Text, Language);
            token.ThrowIfCancellationRequested();

            // Offline E-Code glossary quick links for any E-codes detected in the OCR text
            var mentioned = ECodeCatalog.ExtractMentionedCodes(text.Text);
            if (mentioned.Count > 0)
            {
                var ecWrap = new FlexLayout { Wrap = Microsoft.Maui.Layouts.FlexWrap.Wrap };
                foreach (var ec in mentioned)
                {
                    var codeKey = ec.Code;
                    var btn = new Button
                    {
                        Text = $"📖 {ec.Code} · {ec.Name}",
                        BackgroundColor = Color.FromArgb("#E8F7EE"),
                        TextColor = Color.FromArgb("#0F8A43"),
                        FontSize = 11,
                        FontAttributes = FontAttributes.Bold,
                        CornerRadius = 14,
                        Padding = new Thickness(10, 5),
                        Margin = new Thickness(0, 0, 6, 6)
                    };
                    btn.Clicked += async (_, _) => await Navigation.PushModalAsync(new NavigationPage(new ECodeGlossaryPage(codeKey)));
                    ecWrap.Add(btn);
                }
                results.Add(ecWrap);
            }

            results.Add(new Label { Text = $"{assessment.Profile}\n{assessment.RuleVersion}\n{Ui.T("ocrAnalysisDisclaimer")}\n{HelalHaram.Shared.PrivacyNotice.Limits}", FontSize = 11, TextColor = Color.FromArgb("#7D8E86") });
        }
        catch (OperationCanceledException) { if (visible) status.Text = Ui.T("ocrRequestFailed"); }
        catch (Exception) { status.Text = Ui.T("ocrAnalysisFailed"); }
        finally { SetBusy(false); }
    }

    // ========================================================================
    // Menü Helal / Haram / Şüpheli Görsel Analiz Kartları (Hem OCR hem Elle Giriş)
    // ========================================================================
    internal static void AppendMenuAnalysisCards(VerticalStackLayout target, MenuAnalysisResult analysis)
    {
        var hasRestricted = analysis.Restricted.Count > 0;
        var hasUncertain = analysis.Uncertain.Count > 0;

        // 1. Üst Özet Durum Kartı (Kırmızı / Sarı / Yeşil)
        var (bannerBg, bannerStroke, bannerFg, iconBg, iconSymbol, headline, summaryText) = hasRestricted
            ? ("#FDECEC", "#F0A8A8", "#991B1B", "#DC2626", "⛔",
               "HARAM / KISITLI İÇERİK TESPİT EDİLDİ",
               $"Menüde domuz türevi, alkol veya kısıtlı katkı geçen {analysis.Restricted.Count} yemek/satır bulundu. Kırmızı etiketli ürünlerden kaçının.")
            : hasUncertain
                ? ("#FEF6E4", "#EBD08E", "#8A4F08", "#D97706", "⚠",
                   "ŞÜPHELİ / İŞLETMEYE SORULACAK YEMEKLER VAR",
                   $"Bariz domuz/alkol ifadesi görülmedi ancak et, kesim, jelatin veya sos teyidi gereken {analysis.Uncertain.Count} satır bulundu.")
                : ("#E8F7EE", "#AEE0C1", "#0B5D2F", "#0EA84B", "✓",
                   "MENÜ METNİNDE KISITLI İFADE RASTLANMADI",
                   "Okunan satırlarda domuz veya alkol ifadesi görülmedi. Yine de gizli sos, et suyu ve ortak ızgara/yağ için işletmeye danışın.");

        var heroGrid = new Grid { ColumnDefinitions = [new ColumnDefinition(new GridLength(44)), new ColumnDefinition(GridLength.Star)], ColumnSpacing = 12 };
        heroGrid.Add(new Border
        {
            WidthRequest = 44,
            HeightRequest = 44,
            StrokeThickness = 0,
            BackgroundColor = Color.FromArgb(iconBg),
            StrokeShape = new RoundRectangle { CornerRadius = 22 },
            VerticalOptions = LayoutOptions.Start,
            Content = new Label { Text = iconSymbol, FontSize = 20, FontAttributes = FontAttributes.Bold, TextColor = Colors.White, HorizontalTextAlignment = TextAlignment.Center, VerticalTextAlignment = TextAlignment.Center }
        }, 0, 0);

        var heroInfo = new VerticalStackLayout { Spacing = 6 };
        heroInfo.Add(new Label { Text = headline, FontSize = 15, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb(bannerFg) });
        heroInfo.Add(new Label { Text = summaryText, FontSize = 13, LineHeight = 1.35, TextColor = Color.FromArgb("#26352E") });

        // Sayı rozetleri (Kırmızı / Sarı / Yeşil)
        var counts = new FlexLayout { Wrap = Microsoft.Maui.Layouts.FlexWrap.Wrap };
        Border CountPill(string txt, string bg, string fg) => new()
        {
            Padding = new Thickness(10, 4),
            Margin = new Thickness(0, 4, 6, 0),
            BackgroundColor = Color.FromArgb(bg),
            StrokeThickness = 0,
            StrokeShape = new RoundRectangle { CornerRadius = 99 },
            Content = new Label { Text = txt, FontSize = 11, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb(fg) }
        };
        counts.Add(CountPill($"⛔ {analysis.Restricted.Count} Haram / Kısıtlı", "#FFFFFFDD", "#B91C1C"));
        counts.Add(CountPill($"⚠ {analysis.Uncertain.Count} Şüpheli / Sor", "#FFFFFFDD", "#9A5B0E"));
        counts.Add(CountPill($"✓ {analysis.ClearLines.Count} Risk İfadesi Yok", "#FFFFFFDD", "#0F8A43"));
        heroInfo.Add(counts);
        heroGrid.Add(heroInfo, 1, 0);

        target.Add(new Border
        {
            Padding = 16,
            BackgroundColor = Color.FromArgb(bannerBg),
            Stroke = Color.FromArgb(bannerStroke),
            StrokeThickness = 1.5,
            StrokeShape = new RoundRectangle { CornerRadius = 20 },
            Content = heroGrid
        });

        // 2. KIRMIZI KARTLAR — BARİZ HARAM / KISITLI YEMEKLER
        if (analysis.Restricted.Count > 0)
        {
            target.Add(new Label { Text = $"⛔ HARAM / KISITLI BULUNANLAR ({analysis.Restricted.Count})", FontSize = 12, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#B91C1C"), Margin = new Thickness(4, 4, 0, -4) });
            foreach (var item in analysis.Restricted)
                target.Add(MenuFindingCard(item, true));
        }

        // 3. SARI KARTLAR — ŞÜPHELİ / KESİM & SOS SORULACAKLAR
        if (analysis.Uncertain.Count > 0)
        {
            target.Add(new Label { Text = $"⚠ ŞÜPHELİ · İŞLETMEYE SORULACAKLAR ({analysis.Uncertain.Count})", FontSize = 12, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#9A5B0E"), Margin = new Thickness(4, 6, 0, -4) });
            foreach (var item in analysis.Uncertain)
                target.Add(MenuFindingCard(item, false));
        }

        // 4. YEŞİL ÖZET KARTI — METİNDE RİSKLİ İFADE RASTLANMAYANLAR
        if (analysis.ClearLines.Count > 0)
        {
            var clearStack = new VerticalStackLayout { Spacing = 6 };
            clearStack.Add(new Label { Text = $"✓ RİSKLİ İFADE RASTLANMAYAN SATIRLAR ({analysis.ClearLines.Count})", FontSize = 12, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#0F8A43") });
            foreach (var line in analysis.ClearLines.Take(12))
                clearStack.Add(new Label { Text = "• " + line, FontSize = 13, TextColor = Color.FromArgb("#243B35") });
            if (analysis.ClearLines.Count > 12)
                clearStack.Add(new Label { Text = $"+ {analysis.ClearLines.Count - 12} satır daha...", FontSize = 12, TextColor = Color.FromArgb("#5E7168") });
            clearStack.Add(new Label { Text = "ⓘ Metinde domuz/alkol/et kelimesi geçmese de gizli sos, et suyu ve ortak ızgara için işletmeden teyit alın.", FontSize = 11, TextColor = Color.FromArgb("#5E7168"), Margin = new Thickness(0, 4, 0, 0) });

            target.Add(new Border
            {
                Padding = 16,
                BackgroundColor = Color.FromArgb("#F3FBF6"),
                Stroke = Color.FromArgb("#BCE6CC"),
                StrokeThickness = 1,
                StrokeShape = new RoundRectangle { CornerRadius = 18 },
                Content = clearStack
            });
        }
    }

    private static Border MenuFindingCard(MenuLineFinding item, bool isRestricted)
    {
        var pillBg = isRestricted ? "#DC2626" : "#FEF3C7";
        var pillFg = isRestricted ? "#FFFFFF" : "#92400E";
        var pillText = isRestricted ? "⛔ HARAM / KISITLI" : "⚠ ŞÜPHELİ · SOR";
        var borderStroke = isRestricted ? "#F3BDBD" : "#EFE0B2";

        var stack = new VerticalStackLayout { Spacing = 6 };
        var topRow = new Grid { ColumnDefinitions = [new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star)], ColumnSpacing = 8 };
        topRow.Add(new Border
        {
            Padding = new Thickness(10, 4),
            BackgroundColor = Color.FromArgb(pillBg),
            StrokeThickness = 0,
            StrokeShape = new RoundRectangle { CornerRadius = 99 },
            Content = new Label { Text = pillText, FontSize = 11, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb(pillFg) }
        }, 0, 0);
        topRow.Add(new Label
        {
            Text = item.CategoryLabel,
            FontSize = 12,
            FontAttributes = FontAttributes.Bold,
            TextColor = Color.FromArgb(isRestricted ? "#B91C1C" : "#9A5B0E"),
            VerticalTextAlignment = TextAlignment.Center,
            HorizontalTextAlignment = TextAlignment.End
        }, 1, 0);
        stack.Add(topRow);

        stack.Add(new Label { Text = item.Line, FontSize = 15, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#15241E") });
        stack.Add(new Border
        {
            Padding = new Thickness(10, 5),
            BackgroundColor = Color.FromArgb(isRestricted ? "#FFF5F5" : "#FFFBEB"),
            StrokeThickness = 0,
            HorizontalOptions = LayoutOptions.Start,
            StrokeShape = new RoundRectangle { CornerRadius = 8 },
            Content = new Label { Text = $"Tespit edilen: {item.MatchedTerms}", FontSize = 12, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb(isRestricted ? "#B91C1C" : "#B45309") }
        });
        stack.Add(new Label { Text = item.Reason, FontSize = 12, TextColor = Color.FromArgb("#4B5C54") });

        return new Border
        {
            Padding = 16,
            BackgroundColor = Colors.White,
            Stroke = Color.FromArgb(borderStroke),
            StrokeThickness = isRestricted ? 1.5 : 1,
            StrokeShape = new RoundRectangle { CornerRadius = 18 },
            Shadow = new Shadow { Brush = Color.FromArgb("#0D291C"), Offset = new Point(0, 3), Radius = 10, Opacity = 0.06f },
            Content = stack
        };
    }

    private sealed class Assessment
    {
        public string Status { get; set; } = "";
        public string Summary { get; set; } = "";
        public string Coverage { get; set; } = "";
        public string Profile { get; set; } = "";
        public string RuleVersion { get; set; } = "";
        public List<Finding>? Findings { get; set; }
    }

    private sealed class Finding
    {
        public string Ingredient { get; set; } = "";
        public string MatchedText { get; set; } = "";
        public string Severity { get; set; } = "";
        public string Reason { get; set; } = "";
        public string SourceTitle { get; set; } = "";
        public string SourceUrl { get; set; } = "";
    }
}
