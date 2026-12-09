using System.Text.Json;
using Microsoft.Maui.Controls.Shapes;

namespace helalharam;

public sealed class ConnectionCheckPage : ContentPage
{
    private readonly Label targetLabel = new() { FontSize = 14, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#18241F") };
    private readonly Label status = new() { Text = Ui.T("connectionStart"), FontSize = 14, TextColor = Color.FromArgb("#3D4F47") };
    private readonly Button check = new()
    {
        Text = Ui.T("connectionButton"),
        BackgroundColor = Color.FromArgb("#0EA84B"),
        TextColor = Colors.White,
        FontAttributes = FontAttributes.Bold,
        FontSize = 15,
        CornerRadius = 14,
        Padding = new Thickness(16, 13)
    };
    private readonly Button emulatorBtn = new() { Text = "Android Emülatör (10.0.2.2)", FontSize = 13, CornerRadius = 12, Padding = new Thickness(12, 10) };
    private readonly Button usbBtn = new() { Text = "USB Tablet / Cihaz (127.0.0.1)", FontSize = 13, CornerRadius = 12, Padding = new Thickness(12, 10) };
    private CancellationTokenSource? pending;

    public ConnectionCheckPage()
    {
        Title = Ui.T("connectionTitle");
        BackgroundColor = Color.FromArgb("#F7F9F8");
        FlowDirection = Ui.Direction;

        var body = new VerticalStackLayout { Padding = new Thickness(18, 16, 18, 28), Spacing = 14 };
        body.Add(new Label { Text = Ui.T("connectionHeading"), FontSize = 24, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#18241F") });
        body.Add(new Label { Text = Ui.T("connectionScope"), FontSize = 13, TextColor = Color.FromArgb("#5E7168") });

        // Device Mode Selector Card (Emulator vs USB Physical Tablet)
        var modeStack = new VerticalStackLayout { Spacing = 10 };
        modeStack.Add(new Label { Text = Ui.T("connectionModeHeading").ToUpperInvariant(), FontSize = 12, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#5E7168") });
        modeStack.Add(emulatorBtn);
        modeStack.Add(usbBtn);
        modeStack.Add(targetLabel);
        modeStack.Add(new Label { Text = Ui.T("connectionUsbHint"), FontSize = 12, TextColor = Color.FromArgb("#5E7168") });
        modeStack.Add(new Border
        {
            Padding = 10,
            BackgroundColor = Color.FromArgb("#F5F7F6"),
            Stroke = Color.FromArgb("#E5ECE8"),
            StrokeShape = new RoundRectangle { CornerRadius = 10 },
            Content = new Label { Text = "adb reverse tcp:5088 tcp:5088", FontSize = 13, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#0F8A43") }
        });
        body.Add(Card(modeStack));

        emulatorBtn.Clicked += (_, _) => { ApiConfig.Mode = ApiConfig.ModeEmulator; SyncModeUi(); };
        usbBtn.Clicked += (_, _) => { ApiConfig.Mode = ApiConfig.ModeUsbDevice; SyncModeUi(); };

        // Connection Test Card
        var testStack = new VerticalStackLayout { Spacing = 12 };
        testStack.Add(status);
        testStack.Add(check);
        body.Add(Card(testStack));
        check.Clicked += async (_, _) => await CheckAsync();

        // Server Launch Instructions
        var helpStack = new VerticalStackLayout { Spacing = 6 };
        helpStack.Add(new Label { Text = Ui.T("connectionLaunchInstruction"), FontSize = 12, TextColor = Color.FromArgb("#5E7168") });
        helpStack.Add(new Label { Text = "dotnet run --project BlazorApp1/BlazorApp1.csproj --launch-profile http", FontSize = 12, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#18241F") });
        helpStack.Add(new Label { Text = Ui.T("connectionEmulatorNotice"), FontSize = 12, TextColor = Color.FromArgb("#6B7B74") });
        body.Add(Card(helpStack));

        ToolbarItems.Add(new ToolbarItem(Ui.T("close"), null, async () => await Navigation.PopModalAsync()));
        Content = new ScrollView { Content = body };
        SyncModeUi();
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

    private void SyncModeUi()
    {
        var isUsb = ApiConfig.Mode == ApiConfig.ModeUsbDevice;
        emulatorBtn.BackgroundColor = isUsb ? Color.FromArgb("#F2F6F4") : Color.FromArgb("#0EA84B");
        emulatorBtn.TextColor = isUsb ? Color.FromArgb("#3D4F47") : Colors.White;
        emulatorBtn.FontAttributes = isUsb ? FontAttributes.None : FontAttributes.Bold;

        usbBtn.BackgroundColor = isUsb ? Color.FromArgb("#0EA84B") : Color.FromArgb("#F2F6F4");
        usbBtn.TextColor = isUsb ? Colors.White : Color.FromArgb("#3D4F47");
        usbBtn.FontAttributes = isUsb ? FontAttributes.Bold : FontAttributes.None;

        targetLabel.Text = $"{Ui.T("connectionTarget")}: {ApiConfig.BaseUrl}";
        status.TextColor = Color.FromArgb("#3D4F47");
        status.Text = Ui.T("connectionStart");
    }

    private async Task CheckAsync()
    {
        if (pending is not null) return;
        using var attempt = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        pending = attempt;
        check.IsEnabled = false;
        status.TextColor = Color.FromArgb("#3D4F47");
        status.Text = Ui.T("connectionConnecting");
        try
        {
            using var client = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false }) { BaseAddress = ApiConfig.BaseUri };
            using var response = await client.GetAsync("api/products", HttpCompletionOption.ResponseHeadersRead, attempt.Token);
            if (!response.IsSuccessStatusCode) { status.TextColor = Color.FromArgb("#B91C1C"); status.Text = Ui.F("connectionHttpError", (int)response.StatusCode); return; }
            if (response.Content.Headers.ContentType?.MediaType != "application/json") { status.TextColor = Color.FromArgb("#B91C1C"); status.Text = Ui.T("connectionWrongContent"); return; }
            using var stream = await response.Content.ReadAsStreamAsync(attempt.Token);
            using var json = await JsonDocument.ParseAsync(stream, cancellationToken: attempt.Token);
            attempt.Token.ThrowIfCancellationRequested();
            if (json.RootElement.ValueKind == JsonValueKind.Array)
            {
                status.TextColor = Color.FromArgb("#0F8A43");
                status.Text = "✓ " + Ui.T("connectionSuccess");
            }
            else
            {
                status.TextColor = Color.FromArgb("#B5720C");
                status.Text = Ui.T("connectionUnexpectedFormat");
            }
        }
        catch (OperationCanceledException) { if (ReferenceEquals(pending, attempt)) { status.TextColor = Color.FromArgb("#B91C1C"); status.Text = Ui.T("connectionTimeout"); } }
        catch (Exception ex) when (ex is HttpRequestException or System.Net.WebException or IOException) { status.TextColor = Color.FromArgb("#B91C1C"); status.Text = Ui.T("connectionUnavailable"); }
        catch (JsonException) { status.TextColor = Color.FromArgb("#B91C1C"); status.Text = Ui.T("connectionParseError"); }
        finally { if (ReferenceEquals(pending, attempt)) { pending = null; check.IsEnabled = true; } }
    }

    protected override void OnDisappearing()
    {
        pending?.Cancel();
        pending = null;
        check.IsEnabled = true;
        base.OnDisappearing();
    }
}
