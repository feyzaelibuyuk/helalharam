using Microsoft.Maui.Controls.Shapes;
using ZXing.Net.Maui;
using ZXing.Net.Maui.Controls;

namespace helalharam;

public sealed class BarcodeScannerPage : ContentPage
{
    private readonly HttpClient client;
    private readonly Grid cameraHost = new() { HeightRequest = 320, BackgroundColor = Color.FromArgb("#1C242B") };
    private readonly Label status = new() { Text = "Kamera hazırlanıyor…", FontSize = 12, TextColor = Color.FromArgb("#6B7B74"), HorizontalTextAlignment = TextAlignment.Center };
    private readonly Entry manual = new() { Placeholder = "Örn: 8690504…", Keyboard = Keyboard.Numeric, MaxLength = 14, TextColor = Color.FromArgb("#18241F"), PlaceholderColor = Color.FromArgb("#94A39C") };
    private CameraBarcodeReaderView? reader;
    private bool active;
    private bool opening;
    private int generation;

    public BarcodeScannerPage(HttpClient httpClient)
    {
        client = httpClient;
        Title = Ui.T("homeTileBarcode");
        BackgroundColor = Color.FromArgb("#F7F9F8");
        FlowDirection = Ui.Direction;

        // Dark Camera Viewfinder with emerald border + scan frame + red laser line (matches Barkod Tarama mockup)
        var scanFrame = new Grid { HeightRequest = 130, WidthRequest = 240, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center, InputTransparent = true };
        scanFrame.Add(new Border
        {
            Stroke = Color.FromArgb("#E8F7EE"),
            StrokeThickness = 2,
            StrokeDashArray = [6, 4],
            BackgroundColor = Colors.Transparent,
            StrokeShape = new RoundRectangle { CornerRadius = 14 }
        });
        scanFrame.Add(new BoxView { HeightRequest = 2, BackgroundColor = Color.FromArgb("#EF4444"), VerticalOptions = LayoutOptions.Center, Margin = new Thickness(6, 0) });
        scanFrame.Add(new Border
        {
            Padding = new Thickness(12, 5),
            BackgroundColor = Color.FromArgb("#CC111827"),
            StrokeThickness = 0,
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.Center,
            StrokeShape = new RoundRectangle { CornerRadius = 8 },
            Content = new Label { Text = Ui.T("barcodeFramePrompt"), TextColor = Colors.White, FontSize = 12, FontAttributes = FontAttributes.Bold }
        });

        var cameraWrapper = new Border
        {
            Stroke = Color.FromArgb("#0EA84B"),
            StrokeThickness = 2,
            BackgroundColor = Color.FromArgb("#1C242B"),
            StrokeShape = new RoundRectangle { CornerRadius = 20 },
            Content = new Grid { Children = { cameraHost, scanFrame } }
        };

        // Bottom Manual Entry + OCR Fallback Card
        var manualRow = new Grid { ColumnDefinitions = [new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto)], ColumnSpacing = 8 };
        manualRow.Add(new Border
        {
            Padding = new Thickness(10, 2),
            BackgroundColor = Color.FromArgb("#F5F7F6"),
            Stroke = Color.FromArgb("#E5ECE8"),
            StrokeThickness = 1,
            StrokeShape = new RoundRectangle { CornerRadius = 12 },
            Content = manual
        }, 0, 0);
        var search = new Button
        {
            Text = Ui.T("barcodeQueryShort"),
            BackgroundColor = Color.FromArgb("#0EA84B"),
            TextColor = Colors.White,
            FontAttributes = FontAttributes.Bold,
            FontSize = 14,
            CornerRadius = 12,
            Padding = new Thickness(18, 0),
            HeightRequest = 44
        };
        search.Clicked += async (_, _) => await OpenAsync(manual.Text);
        manual.Completed += async (_, _) => await OpenAsync(manual.Text);
        manualRow.Add(search, 1, 0);

        var linksRow = new Grid { ColumnDefinitions = [new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Star)], ColumnSpacing = 8 };
        var ocrLink = new Button
        {
            Text = "📷 " + Ui.T("homeTileLabel"),
            BackgroundColor = Color.FromArgb("#EAF2FD"),
            TextColor = Color.FromArgb("#1D5ED6"),
            FontSize = 12,
            FontAttributes = FontAttributes.Bold,
            CornerRadius = 10,
            HeightRequest = 38
        };
        ocrLink.Clicked += async (_, _) => await Navigation.PushAsync(new OcrPage(0));
        var retry = new Button
        {
            Text = "🔄 Kamerayı Aç",
            BackgroundColor = Color.FromArgb("#F2F6F4"),
            TextColor = Color.FromArgb("#3D4F47"),
            FontSize = 12,
            FontAttributes = FontAttributes.Bold,
            CornerRadius = 10,
            HeightRequest = 38
        };
        retry.Clicked += async (_, _) => await StartCameraAsync();
        linksRow.Add(ocrLink, 0, 0);
        linksRow.Add(retry, 1, 0);

        var manualCard = new Border
        {
            Padding = 16,
            BackgroundColor = Colors.White,
            Stroke = Color.FromArgb("#E5ECE8"),
            StrokeThickness = 1,
            StrokeShape = new RoundRectangle { CornerRadius = 18 },
            Content = new VerticalStackLayout
            {
                Spacing = 12,
                Children =
                {
                    new Label { Text = Ui.T("barcodeManualCardTitle"), FontSize = 14, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#18241F") },
                    manualRow,
                    linksRow,
                    status
                }
            }
        };

        var body = new VerticalStackLayout
        {
            Padding = 18,
            Spacing = 14,
            Children =
            {
                cameraWrapper,
                manualCard,
                new Label
                {
                    Text = "Kamera görüntüsü cihazda işlenir. OFF servisine yalnız barkod gönderilir. Emülatörde elle giriş seçeneğini de kullanabilirsiniz.",
                    FontSize = 11,
                    TextColor = Color.FromArgb("#7D8E86"),
                    HorizontalTextAlignment = TextAlignment.Center
                }
            }
        };

        Content = new ScrollView { Content = body };
        ToolbarItems.Add(new ToolbarItem(Ui.T("close"), null, async () => await Navigation.PopModalAsync()));
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        active = true;
        opening = false;
        await StartCameraAsync();
    }

    protected override void OnDisappearing()
    {
        active = false;
        generation++;
        StopCamera();
        base.OnDisappearing();
    }

    private async Task StartCameraAsync()
    {
        var current = ++generation;
        StopCamera();
        try
        {
            if (!BarcodeScanning.IsSupported)
            {
                status.Text = "Bu cihazda kamera taraması desteklenmiyor. Barkodu elle girebilirsiniz.";
                return;
            }
            var permission = await Permissions.CheckStatusAsync<Permissions.Camera>();
            if (permission != PermissionStatus.Granted) permission = await Permissions.RequestAsync<Permissions.Camera>();
            if (!active || current != generation) return;
            if (permission != PermissionStatus.Granted)
            {
                status.Text = "Kamera izni verilmedi. Elle giriş kullanılabilir; izni cihaz ayarlarından değiştirebilirsiniz.";
                return;
            }
            reader = new CameraBarcodeReaderView
            {
                HeightRequest = 320,
                IsDetecting = true,
                Options = new BarcodeReaderOptions { Formats = BarcodeFormats.OneDimensional, AutoRotate = true, Multiple = false }
            };
            reader.BarcodesDetected += OnDetected;
            cameraHost.Children.Add(reader);
            status.Text = "Barkodu çerçeveye alın. Okununca ürün bilgisi açılır.";
        }
        catch (Exception ex) when (ex is PermissionException or FeatureNotSupportedException or InvalidOperationException)
        {
            StopCamera();
            status.Text = "Kamera başlatılamadı. Tekrar deneyin veya barkodu elle girin.";
        }
    }

    private void OnDetected(object? sender, BarcodeDetectionEventArgs e)
    {
        var current = generation;
        var code = e.Results.FirstOrDefault(r => ProductBarcode.IsValid(r.Value))?.Value;
        if (code is null) return;
        MainThread.BeginInvokeOnMainThread(async () =>
        {
            if (active && !opening && current == generation && ReferenceEquals(sender, reader))
                await OpenAsync(code);
        });
    }

    private async Task OpenAsync(string? value)
    {
        if (opening || !active) return;
        var code = value?.Trim() ?? "";
        if (!ProductBarcode.IsValid(code))
        {
            status.Text = "8, 12, 13 veya 14 rakamlı ürün barkodu girin.";
            return;
        }
        opening = true;
        StopCamera();
        try { await Navigation.PushAsync(new OffProductPage(code, client)); }
        catch (InvalidOperationException)
        {
            opening = false;
            status.Text = "Ürün ekranı açılamadı. Tekrar deneyin.";
        }
    }

    private void StopCamera()
    {
        if (reader is null) return;
        reader.IsDetecting = false;
        reader.BarcodesDetected -= OnDetected;
        reader.Handler?.DisconnectHandler();
        cameraHost.Children.Remove(reader);
        reader = null;
    }
}
