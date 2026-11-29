using System.Text.Json;
namespace helalharam;

public sealed class ConnectionCheckPage : ContentPage
{
#if ANDROID
    private const string BaseUrl = "http://10.0.2.2:5088/";
#else
    private const string BaseUrl = "http://localhost:5088/";
#endif
    private readonly Label status = new() { Text = Ui.T("connectionStart"), FontSize = 17 };
    private readonly Button check = new() { Text = Ui.T("connectionButton") };
    private CancellationTokenSource? pending;

    public ConnectionCheckPage()
    {
        Title = Ui.T("connectionTitle"); FlowDirection = Ui.Direction;
        var body = new VerticalStackLayout { Padding = 22, Spacing = 16 };
        body.Add(new Label { Text = Ui.T("connectionHeading"), FontSize = 26, FontAttributes = FontAttributes.Bold });
        body.Add(new Label { Text = Ui.T("connectionScope") });
        body.Add(new Label { Text = Ui.T("connectionTarget") + ": " + BaseUrl });
        body.Add(status); body.Add(check);
        check.Clicked += async (_, _) => await CheckAsync();
        body.Add(new Label { Text = Ui.T("connectionLaunchInstruction") });
        body.Add(new Label { Text = "dotnet run --project BlazorApp1/BlazorApp1.csproj --launch-profile http" });
        body.Add(new Label { Text = Ui.T("connectionEmulatorNotice") });
        var close = new Button { Text = Ui.T("close") };
        close.Clicked += async (_, _) => await Navigation.PopModalAsync(); body.Add(close);
        Content = new ScrollView { Content = body };
    }

    private async Task CheckAsync()
    {
        if (pending is not null) return;
        using var attempt = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        pending = attempt; check.IsEnabled = false; status.Text = Ui.T("connectionConnecting");
        try
        {
            using var client = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false }) { BaseAddress = new Uri(BaseUrl) };
            using var response = await client.GetAsync("api/products", HttpCompletionOption.ResponseHeadersRead, attempt.Token);
            if (!response.IsSuccessStatusCode) { status.Text = Ui.F("connectionHttpError", (int)response.StatusCode); return; }
            if (response.Content.Headers.ContentType?.MediaType != "application/json") { status.Text = Ui.T("connectionWrongContent"); return; }
            using var stream = await response.Content.ReadAsStreamAsync(attempt.Token);
            using var json = await JsonDocument.ParseAsync(stream, cancellationToken: attempt.Token);
            attempt.Token.ThrowIfCancellationRequested();
            status.Text = json.RootElement.ValueKind == JsonValueKind.Array
                ? Ui.T("connectionSuccess")
                : Ui.T("connectionUnexpectedFormat");
        }
        catch (OperationCanceledException) { if (ReferenceEquals(pending, attempt)) status.Text = Ui.T("connectionTimeout"); }
        catch (HttpRequestException) { status.Text = Ui.T("connectionUnavailable"); }
        catch (JsonException) { status.Text = Ui.T("connectionParseError"); }
        finally { if (ReferenceEquals(pending, attempt)) { pending = null; check.IsEnabled = true; } }
    }
    protected override void OnDisappearing()
    {
        pending?.Cancel(); pending = null; check.IsEnabled = true;
        base.OnDisappearing();
    }
}
