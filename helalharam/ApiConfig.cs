namespace helalharam;

// ============================================================================
// Mobil Uygulamanın Backend REST API Bağlantı Yapılandırması (OOP Kapsülleme)
// - Fiziksel Android tablette USB kablo (adb reverse) üzerinden http://127.0.0.1:5088/ adresine,
// - Android Emülatör'de ise bilgisayarın yerel sunucusu olan http://10.0.2.2:5088/ adresine bağlanır.
// - Tüm mobil sayfalar (OffProductPage, ProductDetailsPage vb.) HttpClient'ı buradan alır.
// ============================================================================
internal static class ApiConfig
{
    private const string ModeKey = "api-connection-mode-v1";
    public const string ModeEmulator = "emulator";
    public const string ModeUsbDevice = "usb";

    // Cihazın fiziksel tablet mi yoksa emülatör mü olduğunu otomatik algılar.
    private static string DefaultMode =>
        DeviceInfo.Current.DeviceType == DeviceType.Virtual ? ModeEmulator : ModeUsbDevice;

    public static string Mode
    {
        get
        {
            var saved = Preferences.Default.Get(ModeKey, "");
            if (saved == ModeUsbDevice) return ModeUsbDevice;
            if (saved == ModeEmulator) return ModeEmulator;
            return DefaultMode;
        }
        set => Preferences.Default.Set(ModeKey, value == ModeUsbDevice ? ModeUsbDevice : ModeEmulator);
    }

    public static string BaseUrl
    {
        get
        {
#if ANDROID
            return Mode == ModeUsbDevice ? "http://127.0.0.1:5088/" : "http://10.0.2.2:5088/";
#else
            return "http://localhost:5088/";
#endif
        }
    }

    public static Uri BaseUri => new(BaseUrl);

    public static HttpClient CreateClient(TimeSpan? timeout = null) =>
        new() { BaseAddress = BaseUri, Timeout = timeout ?? TimeSpan.FromSeconds(15) };
}
