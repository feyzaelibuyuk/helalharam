using System.Text.RegularExpressions;
using Microsoft.Maui.Controls.Shapes;
using ZXing;
using ZXing.Common;
using ZXing.Net.Maui;
using ZXing.Net.Maui.Controls;

namespace helalharam;

// ============================================================================
// Mobil Barkod Tarama Ekranı (OOP Kalıtım: ContentPage)
// 3 farklı barkod okuma yöntemi sunar:
// 1) Canlı kamera taraması (ZXing.Net.Maui — EAN-13/8, UPC-A/E, QR, Code128)
// 2) Net otofokuslu fotoğraf çekip barkod çözme (ZXing Bitmap + ML Kit OCR + GS1 rakam doğrulaması)
// 3) Elle barkod girişi → Backend /api/products/by-barcode ve /api/off/products/{barcode} sorgusu
// ============================================================================
public sealed class BarcodeScannerPage : ContentPage
{
    private readonly HttpClient client;
    private readonly Grid cameraHost = new() { HeightRequest = 360, BackgroundColor = Color.FromArgb("#1C242B") };
    private readonly Label status = new() { Text = "Kamera hazırlanıyor…", FontSize = 12, TextColor = Color.FromArgb("#4B5C54"), HorizontalTextAlignment = TextAlignment.Center };
    private readonly Entry manual = new() { Placeholder = "Örn: 8690504…", Keyboard = Keyboard.Numeric, MaxLength = 14, TextColor = Color.FromArgb("#18241F"), PlaceholderColor = Color.FromArgb("#94A39C") };
    private readonly Button torchBtn = new()
    {
        Text = "⚡",
        FontSize = 18,
        WidthRequest = 44,
        HeightRequest = 44,
        CornerRadius = 22,
        Padding = 0,
        BackgroundColor = Color.FromArgb("#AA334155"),
        TextColor = Colors.White,
        HorizontalOptions = LayoutOptions.Center,
        VerticalOptions = LayoutOptions.End,
        Margin = new Thickness(0, 0, 0, 14)
    };
    private CameraBarcodeReaderView? reader;
    private bool active;
    private bool opening;
    private bool photoBusy;
    private int generation;

    public BarcodeScannerPage(HttpClient httpClient)
    {
        client = httpClient;
        Title = Ui.T("homeTileBarcode");
        BackgroundColor = Color.FromArgb("#F7F9F8");
        FlowDirection = Ui.Direction;

        // Dark Camera Viewfinder with emerald border + scan frame + red laser + working torch button
        var scanFrame = new Grid { HeightRequest = 140, WidthRequest = 260, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center, InputTransparent = true };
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

        var hasFlash = DeviceHasCameraFlash();
        torchBtn.IsVisible = hasFlash;
        torchBtn.Clicked += (_, _) =>
        {
            if (reader is null || !hasFlash) return;
            try
            {
                reader.IsTorchOn = !reader.IsTorchOn;
                torchBtn.BackgroundColor = Color.FromArgb(reader.IsTorchOn ? "#EE0EA84B" : "#AA334155");
            }
            catch (Exception) { }
        };

        var cameraWrapper = new Border
        {
            Stroke = Color.FromArgb("#0EA84B"),
            StrokeThickness = 2,
            BackgroundColor = Color.FromArgb("#1C242B"),
            StrokeShape = new RoundRectangle { CornerRadius = 20 },
            Content = new Grid { Children = { cameraHost, scanFrame, torchBtn } }
        };

        // Sharp Native Autofocus Photo Barcode Reader (ideal for tablets whose live preview struggles with close focus!)
        var sharpPhotoBtn = new Button
        {
            Text = "📸 Net Fotoğraf Çekerek Barkod Oku (Önerilen)",
            BackgroundColor = Color.FromArgb("#0EA84B"),
            TextColor = Colors.White,
            FontAttributes = FontAttributes.Bold,
            FontSize = 14,
            CornerRadius = 14,
            Padding = new Thickness(14, 13)
        };
        sharpPhotoBtn.Clicked += async (_, _) => await CaptureAndDecodeBarcodeAsync();

        // Manual Entry + OCR Fallback Card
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
            Text = "🔄 Kamerayı Yenile",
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
                sharpPhotoBtn,
                manualCard,
                new Label
                {
                    Text = "İpucu: Tablet kameraları yakın çekimde bulanık kalabilir; barkodu ~20 cm uzakta tutun veya 'Net Fotoğraf Çekerek Barkod Oku' düğmesini kullanın.",
                    FontSize = 11,
                    TextColor = Color.FromArgb("#6B7B74"),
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
        if (!photoBusy) await StartCameraAsync();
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
                status.Text = "Bu cihazda canlı kamera taraması desteklenmiyor. Fotoğraf çekebilir veya barkodu elle girebilirsiniz.";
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
                HeightRequest = 360,
                CameraLocation = CameraLocation.Rear,
                IsDetecting = true,
                Options = new BarcodeReaderOptions
                {
                    Formats = BarcodeFormats.OneDimensional,
                    AutoRotate = true,
                    Multiple = false,
                    TryHarder = true,
                    TryInverted = true
                }
            };
            reader.BarcodesDetected += OnDetected;
            cameraHost.Children.Add(reader);
            torchBtn.BackgroundColor = Color.FromArgb("#AA334155");
            status.Text = "Barkodu ~20 cm uzaktan çerçeveye getirin veya alttaki net fotoğraf düğmesini kullanın.";
        }
        catch (Exception ex) when (ex is PermissionException or FeatureNotSupportedException or InvalidOperationException)
        {
            StopCamera();
            status.Text = "Kamera başlatılamadı. Net fotoğraf düğmesini kullanın veya barkodu elle girin.";
        }
    }

    private async Task CaptureAndDecodeBarcodeAsync()
    {
        if (photoBusy || opening) return;
        photoBusy = true;
        StopCamera();
        try
        {
            if (!MediaPicker.Default.IsCaptureSupported)
            {
                status.Text = "Bu cihazda fotoğraf çekimi desteklenmiyor.";
                return;
            }
            status.Text = "Kamerayla barkod fotoğrafı çekin…";
            var photo = await MediaPicker.Default.CapturePhotoAsync(new MediaPickerOptions { Title = "Barkod fotoğrafı" });
            if (photo is null)
            {
                status.Text = "Fotoğraf çekimi iptal edildi.";
                if (active) await StartCameraAsync();
                return;
            }
            status.Text = "Barkod çözümleniyor…";
            var bytes = await OcrImage.ReadAsync(photo, CancellationToken.None);

            // 1. Decode barcode bars directly from full-resolution image via ZXing
            var code = DecodeBarcodeFromImage(bytes);

            // 2. Fallback: read digits printed under barcode via local MLKit Latin OCR + strict GS1 check digit
            if (code is null)
            {
                var ocrText = await ScriptOcr.ReadAsync(bytes, "latin", CancellationToken.None);
                code = ExtractValidBarcodeFromText(ocrText);
            }

            if (code is not null)
            {
                manual.Text = code;
                status.Text = $"Barkod okundu: {code}";
                active = true;
                await OpenAsync(code);
                return;
            }

            status.Text = "Fotoğraftan geçerli barkod okunamadı. Daha net ve yakın çekin ya da elle girin.";
            if (active) await StartCameraAsync();
        }
        catch (PermissionException)
        {
            status.Text = "Kamera izni verilmedi.";
        }
        catch (Exception)
        {
            status.Text = "Fotoğraf işlenemedi. Barkodu elle girebilirsiniz.";
            if (active) await StartCameraAsync();
        }
        finally
        {
            photoBusy = false;
        }
    }

    private static string? DecodeBarcodeFromImage(byte[] imageBytes)
    {
#if ANDROID
        try
        {
            using var bitmap = Android.Graphics.BitmapFactory.DecodeByteArray(imageBytes, 0, imageBytes.Length);
            if (bitmap is null) return null;
            var width = bitmap.Width;
            var height = bitmap.Height;
            var pixels = new int[width * height];
            bitmap.GetPixels(pixels, 0, width, 0, 0, width, height);
            var rgb = new byte[width * height * 3];
            for (var i = 0; i < pixels.Length; i++)
            {
                var p = pixels[i];
                rgb[i * 3] = (byte)((p >> 16) & 0xFF);
                rgb[i * 3 + 1] = (byte)((p >> 8) & 0xFF);
                rgb[i * 3 + 2] = (byte)(p & 0xFF);
            }
            var source = new RGBLuminanceSource(rgb, width, height, RGBLuminanceSource.BitmapFormat.RGB24);
            var reader = new BarcodeReaderGeneric
            {
                AutoRotate = true,
                Options = new DecodingOptions
                {
                    TryHarder = true,
                    TryInverted = true,
                    PossibleFormats = [ZXing.BarcodeFormat.EAN_13, ZXing.BarcodeFormat.EAN_8, ZXing.BarcodeFormat.UPC_A, ZXing.BarcodeFormat.UPC_E, ZXing.BarcodeFormat.ITF]
                }
            };
            var result = reader.Decode(source);
            if (result is not null && ProductBarcode.IsValid(result.Text)) return result.Text;
        }
        catch (Exception) { }
#endif
        return null;
    }

    private static string? ExtractValidBarcodeFromText(string? ocrText)
    {
        if (string.IsNullOrWhiteSpace(ocrText)) return null;
        foreach (var line in ocrText.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries))
        {
            var digitsOnly = Regex.Replace(line, @"[^\d]", "");
            if (ProductBarcode.IsValid(digitsOnly) && HasValidGs1CheckDigit(digitsOnly))
                return digitsOnly;
            foreach (Match m in Regex.Matches(line, @"(?:\d[\s\-]?){8,14}"))
            {
                var candidate = Regex.Replace(m.Value, @"[^\d]", "");
                if (ProductBarcode.IsValid(candidate) && HasValidGs1CheckDigit(candidate))
                    return candidate;
            }
        }
        return null;
    }

    private static bool HasValidGs1CheckDigit(string digits)
    {
        if (digits.Length is not (8 or 12 or 13 or 14)) return false;
        var sum = 0;
        var weight = 3;
        for (var i = digits.Length - 2; i >= 0; i--)
        {
            sum += (digits[i] - '0') * weight;
            weight = weight == 3 ? 1 : 3;
        }
        var check = (10 - (sum % 10)) % 10;
        return check == (digits[^1] - '0');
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
        var currentReader = reader;
        reader = null;
        try
        {
            if (DeviceHasCameraFlash() && currentReader.IsTorchOn)
                currentReader.IsTorchOn = false;
        }
        catch (Exception) { }
        try { currentReader.IsDetecting = false; } catch (Exception) { }
        currentReader.BarcodesDetected -= OnDetected;
        try { cameraHost.Children.Remove(currentReader); } catch (Exception) { }
        try { currentReader.Handler?.DisconnectHandler(); } catch (Exception) { }
    }

    private static bool DeviceHasCameraFlash()
    {
#if ANDROID
        try
        {
            return Android.App.Application.Context?.PackageManager?.HasSystemFeature(Android.Content.PM.PackageManager.FeatureCameraFlash) == true;
        }
        catch (Exception) { return false; }
#else
        return false;
#endif
    }
}
