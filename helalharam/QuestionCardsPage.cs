using Microsoft.Maui.Controls.Shapes;
using Microsoft.Maui.Media;
#if ANDROID
using Android.Media;
using Android.Speech.Tts;
using AndroidTts = Android.Speech.Tts.TextToSpeech;
#endif

namespace helalharam;

// ============================================================================
// Çok Dilli İşletme Soru Kartları & Seslendirme Ekranı (OOP Kalıtım: ContentPage)
// - Restoran/açık yemeklerde garsona sorulabilecek 8 kritik soruyu 10 dilde sunar.
// - Android tarafında yerel TextToSpeech motorunu kullanır; varsayılan Samsung TTS'te
//   seçili dil yoksa otomatik olarak Google Konuşma Hizmetleri (com.google.android.tts) motoruna geçer.
// - İç sınıflar (TtsInitListener, TtsUtteranceListener) arayüz uygulama ve kalıtım/override örneğidir.
// ============================================================================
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
#if ANDROID
    private readonly Dictionary<string, AndroidTts> androidEngines = new(StringComparer.OrdinalIgnoreCase);
    private AndroidTts? activeAndroidEngine;
#endif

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
    protected override void OnDisappearing()
    {
        visible = false;
        Stop();
#if ANDROID
        ShutdownAndroidEngines();
#endif
        base.OnDisappearing();
    }

    private void Stop()
    {
        generation++;
        speech?.Cancel();
#if ANDROID
        try { activeAndroidEngine?.Stop(); } catch { }
        activeAndroidEngine = null;
#endif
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

#if ANDROID
            var outcome = await SpeakAndroidAsync(text, code, () =>
            {
                if (visible && version == generation && !cts.IsCancellationRequested)
                {
                    MainThread.BeginInvokeOnMainThread(() =>
                    {
                        if (visible && version == generation && !cts.IsCancellationRequested)
                        {
                            status.TextColor = Color.FromArgb("#0F8A43");
                            status.Text = "🔊 " + Ui.T("questionCardsSpeaking");
                            sourceButton.Text = "🔊 " + Ui.T("questionCardsSpeaking");
                        }
                    });
                }
            }, cts.Token);

            if (!visible || version != generation || cts.IsCancellationRequested) return;

            if (outcome == AndroidSpeakResult.Spoken)
            {
                status.TextColor = Color.FromArgb("#0F8A43");
                status.Text = "✓ " + Ui.T("questionCardsDone");
            }
            else if (outcome == AndroidSpeakResult.NoVoice)
            {
                status.TextColor = Color.FromArgb("#B5720C");
                status.Text = Ui.T("questionCardsNoVoice");
            }
            else
            {
                status.TextColor = Color.FromArgb("#B91C1C");
                status.Text = Ui.T("questionCardsUnavailable");
            }
#else
            var locales = (await TextToSpeech.Default.GetLocalesAsync())?.ToList() ?? [];
            if (!visible || version != generation || cts.IsCancellationRequested) return;

            var matching = locales.Where(x => QuestionCards.NormalizeVoiceLanguage(x.Language) == code).ToList();
            var locale = matching.FirstOrDefault(x => !(x.Name ?? "").Contains("network", StringComparison.OrdinalIgnoreCase))
                ?? matching.FirstOrDefault();

            SpeechOptions options;
            if (locale is not null)
            {
                options = new SpeechOptions { Locale = locale, Volume = 1.0f, Pitch = 1.0f };
            }
            else if (code == QuestionCards.NormalizeVoiceLanguage(System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName))
            {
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
#endif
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

#if ANDROID
    private enum AndroidSpeakResult { Spoken, NoVoice, Unavailable }

    private void ShutdownAndroidEngines()
    {
        foreach (var engine in androidEngines.Values)
        {
            try { engine.Stop(); } catch { }
            try { engine.Shutdown(); } catch { }
            try { engine.Dispose(); } catch { }
        }
        androidEngines.Clear();
        activeAndroidEngine = null;
    }

    private async Task<AndroidSpeakResult> SpeakAndroidAsync(string text, string code, Action onStarting, CancellationToken token)
    {
        var candidates = new List<string>();
        var defaultEngine = await GetOrCreateAndroidEngineAsync("", token);
        var defaultPkg = defaultEngine?.DefaultEngine ?? "";

        // Samsung's default TTS engine (com.samsung.SMT) often lacks Turkish/Arabic/Japanese packs,
        // while Google Speech Services (com.google.android.tts) is pre-installed and supports them.
        candidates.Add("");
        if (!string.Equals(defaultPkg, "com.google.android.tts", StringComparison.OrdinalIgnoreCase))
            candidates.Add("com.google.android.tts");

        if (defaultEngine?.Engines is { } installed)
        {
            foreach (var info in installed)
            {
                var pkg = info?.Name;
                if (!string.IsNullOrWhiteSpace(pkg)
                    && !string.Equals(pkg, defaultPkg, StringComparison.OrdinalIgnoreCase)
                    && !candidates.Contains(pkg, StringComparer.OrdinalIgnoreCase))
                {
                    candidates.Add(pkg);
                }
            }
        }

        var anyEngineReady = false;
        foreach (var pkg in candidates)
        {
            token.ThrowIfCancellationRequested();
            var engine = string.IsNullOrEmpty(pkg)
                ? defaultEngine
                : await GetOrCreateAndroidEngineAsync(pkg, token);

            if (engine is null) continue;
            anyEngineReady = true;

            if (!TrySelectAndroidLanguage(engine, code)) continue;

            onStarting();
            activeAndroidEngine = engine;
            var spoken = await SpeakWithAndroidEngineAsync(engine, text, token);
            if (ReferenceEquals(activeAndroidEngine, engine)) activeAndroidEngine = null;

            if (spoken) return AndroidSpeakResult.Spoken;
        }

        return anyEngineReady ? AndroidSpeakResult.NoVoice : AndroidSpeakResult.Unavailable;
    }

    private async Task<AndroidTts?> GetOrCreateAndroidEngineAsync(string packageName, CancellationToken token)
    {
        if (androidEngines.TryGetValue(packageName, out var cached))
            return cached;

        var ready = new TaskCompletionSource<OperationResult>(TaskCreationOptions.RunContinuationsAsynchronously);
        var listener = new TtsInitListener(ready);
        AndroidTts? engine = null;
        try
        {
            var context = Android.App.Application.Context;
            engine = string.IsNullOrEmpty(packageName)
                ? new AndroidTts(context, listener)
                : new AndroidTts(context, listener, packageName);

            using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(token);
            timeoutCts.CancelAfter(TimeSpan.FromSeconds(6));
            using var reg = timeoutCts.Token.Register(() => ready.TrySetResult(OperationResult.Error));

            var initStatus = await ready.Task;
            GC.KeepAlive(listener);
            if (initStatus != OperationResult.Success)
            {
                try { engine.Shutdown(); engine.Dispose(); } catch { }
                return null;
            }

            try
            {
                var attrs = new AudioAttributes.Builder()
                    ?.SetUsage(AudioUsageKind.Media)
                    ?.SetContentType(AudioContentType.Speech)
                    ?.Build();
                if (attrs is not null) engine.SetAudioAttributes(attrs);
            }
            catch { }

            androidEngines[packageName] = engine;
            return engine;
        }
        catch (OperationCanceledException)
        {
            try { engine?.Shutdown(); engine?.Dispose(); } catch { }
            throw;
        }
        catch
        {
            try { engine?.Shutdown(); engine?.Dispose(); } catch { }
            return null;
        }
    }

    private static bool TrySelectAndroidLanguage(AndroidTts engine, string code)
    {
        try
        {
            var voices = engine.Voices;
            if (voices is not null && voices.Count > 0)
            {
                var matching = voices
                    .Where(v => v?.Locale is not null
                        && QuestionCards.NormalizeVoiceLanguage(v.Locale.Language) == code
                        && !(v.Features?.Contains("notInstalled") ?? false))
                    .OrderBy(v => v.IsNetworkConnectionRequired ? 1 : 0)
                    .ToList();

                foreach (var voice in matching)
                {
                    if (voice.Locale is null) continue;
                    var avail = engine.IsLanguageAvailable(voice.Locale);
                    if ((int)avail < (int)LanguageAvailableResult.Available) continue;
                    if (engine.SetVoice(voice) == OperationResult.Success) return true;
                }
            }
        }
        catch { }

        foreach (var locale in BuildAndroidLocales(code))
        {
            try
            {
                var avail = engine.IsLanguageAvailable(locale);
                if ((int)avail < (int)LanguageAvailableResult.Available) continue;
                var setRes = engine.SetLanguage(locale);
                if ((int)setRes >= (int)LanguageAvailableResult.Available) return true;
            }
            catch { }
        }

        return false;
    }

    private static Java.Util.Locale[] BuildAndroidLocales(string code) => code switch
    {
        "tr" => [Java.Util.Locale.ForLanguageTag("tr-TR"), Java.Util.Locale.ForLanguageTag("tr")],
        "en" => [Java.Util.Locale.ForLanguageTag("en-US"), Java.Util.Locale.ForLanguageTag("en-GB"), Java.Util.Locale.ForLanguageTag("en")],
        "ar" => [Java.Util.Locale.ForLanguageTag("ar-SA"), Java.Util.Locale.ForLanguageTag("ar-EG"), Java.Util.Locale.ForLanguageTag("ar")],
        "fr" => [Java.Util.Locale.ForLanguageTag("fr-FR"), Java.Util.Locale.ForLanguageTag("fr")],
        "de" => [Java.Util.Locale.ForLanguageTag("de-DE"), Java.Util.Locale.ForLanguageTag("de")],
        "it" => [Java.Util.Locale.ForLanguageTag("it-IT"), Java.Util.Locale.ForLanguageTag("it")],
        "es" => [Java.Util.Locale.ForLanguageTag("es-ES"), Java.Util.Locale.ForLanguageTag("es-US"), Java.Util.Locale.ForLanguageTag("es")],
        "ja" => [Java.Util.Locale.ForLanguageTag("ja-JP"), Java.Util.Locale.ForLanguageTag("ja")],
        "ko" => [Java.Util.Locale.ForLanguageTag("ko-KR"), Java.Util.Locale.ForLanguageTag("ko")],
        "zh" => [Java.Util.Locale.SimplifiedChinese!, Java.Util.Locale.ForLanguageTag("zh-CN"), Java.Util.Locale.ForLanguageTag("zh")],
        _ => [Java.Util.Locale.ForLanguageTag(code)]
    };

    private static async Task<bool> SpeakWithAndroidEngineAsync(AndroidTts engine, string text, CancellationToken token)
    {
        var utteranceId = Guid.NewGuid().ToString("N");
        var done = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var listener = new TtsUtteranceListener(utteranceId, done);

        engine.SetOnUtteranceProgressListener(listener);
        engine.SetPitch(1.0f);
        engine.SetSpeechRate(0.95f);

        var bundle = new Android.OS.Bundle();
        bundle.PutFloat(AndroidTts.Engine.KeyParamVolume, 1.0f);
        bundle.PutInt(AndroidTts.Engine.KeyParamStream, (int)Android.Media.Stream.Music);

        using var reg = token.Register(() =>
        {
            try { engine.Stop(); } catch { }
            done.TrySetCanceled(token);
        });

        var result = engine.Speak(text, QueueMode.Flush, bundle, utteranceId);
        if (result != OperationResult.Success)
        {
            GC.KeepAlive(listener);
            return false;
        }

        var ok = await done.Task;
        GC.KeepAlive(listener);
        return ok;
    }

    // OOP Arayüz Uygulama (Interface Implementation): Android TTS motorunun hazır olma olayını dinler.
    private sealed class TtsInitListener(TaskCompletionSource<OperationResult> ready)
        : Java.Lang.Object, AndroidTts.IOnInitListener
    {
        public void OnInit(OperationResult status) => ready.TrySetResult(status);
    }

    // OOP Kalıtım + Polimorfizm (Override): Seslendirmenin bitiş/hata/durma olaylarını yakalar.
    private sealed class TtsUtteranceListener(string expectedId, TaskCompletionSource<bool> done)
        : UtteranceProgressListener
    {
        public override void OnStart(string? utteranceId) { }

        public override void OnDone(string? utteranceId)
        {
            if (utteranceId == expectedId) done.TrySetResult(true);
        }

#pragma warning disable CS0672, CA1422
        public override void OnError(string? utteranceId)
        {
            if (utteranceId == expectedId) done.TrySetResult(false);
        }
#pragma warning restore CS0672, CA1422

        public override void OnError(string? utteranceId, TextToSpeechError errorCode)
        {
            if (utteranceId == expectedId) done.TrySetResult(false);
        }

        public override void OnStop(string? utteranceId, bool interrupted)
        {
            if (utteranceId == expectedId) done.TrySetCanceled();
        }
    }
#endif
}
