namespace helalharam;

internal static class ApiConfig
{
    private const string ModeKey = "api-connection-mode-v1";
    public const string ModeEmulator = "emulator";
    public const string ModeUsbDevice = "usb";

    public static string Mode
    {
        get => Preferences.Default.Get(ModeKey, ModeEmulator) == ModeUsbDevice ? ModeUsbDevice : ModeEmulator;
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

    public static HttpClient CreateClient(TimeSpan? timeout = null)
    {
        var client = new HttpClient { BaseAddress = BaseUri };
        if (timeout is { } t) client.Timeout = t;
        return client;
    }
}
