using System.Globalization;
using Microsoft.Maui.Controls.Shapes;

namespace helalharam;

// Shared responsive C# web screen inside MAUI; location permission remains native.
public sealed class TravelPage : ContentPage
{
    private static string BaseUrl => ApiConfig.BaseUrl;
    private readonly WebView web = new();
    private readonly Label status = new()
    {
        FontSize = 12,
        TextColor = Color.FromArgb("#4B5C54"),
        VerticalTextAlignment = TextAlignment.Center,
        LineBreakMode = LineBreakMode.TailTruncation,
        MaxLines = 1
    };
    private CancellationTokenSource lifetime = new();
    private bool locating;

    public TravelPage()
    {
        Title = Ui.T("travelTitle");
        BackgroundColor = Color.FromArgb("#F2F6F3");
        FlowDirection = Ui.Direction;

        // Kapat düğmesi artık yer kaplamayan standart üst araç çubuğunda
        ToolbarItems.Add(new ToolbarItem(Ui.T("close"), null, async () =>
        {
            if (Navigation.NavigationStack.Count > 1) await Navigation.PopAsync();
            else await Navigation.PopModalAsync();
        }));

        // Tek satırlık ince konum çubuğu (eski dev 4 satırlık bar kaldırıldı)
        var locate = new Button
        {
            Text = "📍 " + Ui.T("travelLocateButton"),
            BackgroundColor = Color.FromArgb("#0EA84B"),
            TextColor = Colors.White,
            FontSize = 12,
            FontAttributes = FontAttributes.Bold,
            CornerRadius = 10,
            Padding = new Thickness(12, 6),
            HeightRequest = 34
        };
        locate.Clicked += async (_, _) => await LocateAsync();

        var compactBar = new Grid
        {
            Padding = new Thickness(12, 6),
            ColumnDefinitions = [new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star)],
            ColumnSpacing = 10,
            BackgroundColor = Colors.White
        };
        compactBar.Add(locate, 0, 0);
        compactBar.Add(status, 1, 0);

        var grid = new Grid { RowDefinitions = { new RowDefinition(GridLength.Auto), new RowDefinition(GridLength.Star) } };
        grid.Add(compactBar, 0, 0);
        grid.Add(web, 0, 1);
        Content = grid;

        web.Navigating += async (_, e) =>
        {
            if (Uri.TryCreate(e.Url, UriKind.Absolute, out var uri) && uri.AbsoluteUri.StartsWith(BaseUrl, StringComparison.Ordinal)) return;
            e.Cancel = true;
            if (uri is { Scheme: "https" })
                try { await Browser.Default.OpenAsync(uri, BrowserLaunchMode.SystemPreferred); }
                catch { status.Text = Ui.T("travelExternalLinkError"); }
        };
        web.Navigated += (_, e) =>
        {
            if (e.Result != WebNavigationResult.Success) status.Text = Ui.T("travelPageLoadError");
            else if (string.IsNullOrWhiteSpace(status.Text)) status.Text = "Hazır · Konumunuzu almak için dokunun";
        };
#if ANDROID
        web.HandlerChanged += (_, _) =>
        {
            if (web.Handler?.PlatformView is Android.Webkit.WebView native)
                native.Settings.UserAgentString += " HelalRehber-StudentDemo/0.1";
        };
#endif
        web.Source = LanguageUrl();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        if (lifetime.IsCancellationRequested) { lifetime.Dispose(); lifetime = new(); }
    }

    protected override void OnDisappearing()
    {
        lifetime.Cancel();
        base.OnDisappearing();
    }

    private async Task LocateAsync()
    {
        if (locating) return;
        locating = true;
        var token = lifetime.Token;
        try
        {
            status.Text = "⏳ " + Ui.T("travelLocationStart");
            Location? location = null;
            try
            {
                location = await Geolocation.Default.GetLocationAsync(
                    new GeolocationRequest(GeolocationAccuracy.Medium, TimeSpan.FromSeconds(10)), token);
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested) { throw; }
            catch { }

            // Kapalı alanda (ev/sınıf) canlı GPS gecikirse cihazın son bilinen konumunu yedek al
            location ??= await Geolocation.Default.GetLastKnownLocationAsync();
            token.ThrowIfCancellationRequested();

            if (location is null)
            {
                status.Text = Ui.T("travelLocationUnavailable");
                return;
            }

            var lat = HelalRehber.Shared.TravelRules.Coarse(location.Latitude).ToString(CultureInfo.InvariantCulture);
            var lon = HelalRehber.Shared.TravelRules.Coarse(location.Longitude).ToString(CultureInfo.InvariantCulture);
            var filled = await web.EvaluateJavaScriptAsync($"window.helalTravelSetPosition && window.helalTravelSetPosition({lat},{lon},true)");
            if (!token.IsCancellationRequested)
                status.Text = filled == "true" ? $"✓ Konum bulundu ({lat}, {lon}) — harita açılıyor..." : Ui.T("travelOpenSearchFirst");
        }
        catch (OperationCanceledException) { }
        catch (PermissionException) { status.Text = Ui.T("travelPermissionDenied"); }
        catch (Exception) { if (!token.IsCancellationRequested) status.Text = Ui.T("travelLocationFailed"); }
        finally { locating = false; }
    }

    private static string LanguageUrl() => $"{BaseUrl}travel/ui-language?language={Uri.EscapeDataString(Ui.Language)}";
}
