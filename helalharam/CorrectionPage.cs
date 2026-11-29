using System.Net.Http.Json;
using HelalRehber.Shared;

namespace helalharam;

public sealed class CorrectionPage : ContentPage
{
    private readonly HttpClient client;
    private readonly CorrectionInput draft;
    private readonly Picker field = new() { Title = Ui.T("correctionField") };
    private readonly Editor suggestion = new() { Placeholder = Ui.T("correctionSuggestionPlaceholder"), MaxLength = 2000, HeightRequest = 180 };
    private readonly Entry source = new() { Placeholder = Ui.T("correctionSourcePlaceholder"), MaxLength = 1000, Keyboard = Keyboard.Url };
    private readonly Label status = new();
    private readonly Button send = new() { Text = Ui.T("correctionSubmit") };
    private bool busy;
    private bool sent;
    private bool attempted;
    public CorrectionPage(string kind, string id, string title, HttpClient httpClient)
    {
        client = httpClient; draft = new() { Kind = kind, TargetId = id, SubmissionId = Guid.NewGuid() };
        Title = Ui.T("correctionTitle"); BackgroundColor = Color.FromArgb("#F4F7F2"); FlowDirection = Ui.Direction;
        var body = new VerticalStackLayout { Padding = 22, Spacing = 14 };
        body.Add(new Label { Text = Ui.T("correctionHeading"), FontSize = 25 }); body.Add(new Label { Text = title });
        body.Add(new Label { Text = Ui.T("correctionReviewNote") });
        field.ItemsSource = CorrectionRules.Fields(kind).Select(x => Ui.T(FieldKey(kind, x.Id))).ToArray();
        body.Add(field); body.Add(suggestion); body.Add(source); body.Add(status); body.Add(send);
        body.Add(new Label { Text = Ui.T("correctionSourceNote") });
        Content = new ScrollView { Content = body };
        ToolbarItems.Add(new ToolbarItem(Ui.T("close"), null, async () => await Navigation.PopAsync()));
        send.Clicked += async (_, _) => await SubmitAsync();
    }
    private async Task SubmitAsync()
    {
        if (busy || sent) return;
        // After a timeout, retry exactly the same request id and content until the server confirms it.
        if (!attempted)
        {
            draft.Field = field.SelectedIndex >= 0 ? CorrectionRules.Fields(draft.Kind)[field.SelectedIndex].Id : "";
            draft.Suggestion = suggestion.Text ?? ""; draft.SourceUrl = source.Text ?? "";
            var errors = CorrectionRules.Validate(draft);
            if (errors.Count > 0) { status.Text = string.Join("\n", errors.Select(TranslateValidation)); return; }
        }
        busy = true; send.IsEnabled = false; field.IsEnabled = suggestion.IsEnabled = source.IsEnabled = false;
        try
        {
            attempted = true;
            using var response = await client.PostAsJsonAsync("api/corrections", draft);
            if (response.StatusCode == System.Net.HttpStatusCode.TooManyRequests)
            { status.Text = Ui.T("correctionRateLimit"); return; }
            var result = await response.Content.ReadFromJsonAsync<Result>();
            if (response.IsSuccessStatusCode && result?.Receipt is { } receipt)
            {
                sent = true; status.Text = $"{StatusLabel(receipt.Status)}\n{Ui.F("correctionReceipt", receipt.Id)}\n{Ui.T("correctionCatalogUnchanged")}"; send.Text = Ui.T("correctionSent");
            }
            else
            {
                if (response.StatusCode is System.Net.HttpStatusCode.BadRequest or System.Net.HttpStatusCode.NotFound)
                { attempted = false; draft.SubmissionId = Guid.NewGuid(); field.IsEnabled = suggestion.IsEnabled = source.IsEnabled = true; }
                status.Text = response.StatusCode == System.Net.HttpStatusCode.TooManyRequests ? Ui.T("correctionRateLimit") : result?.Message ?? Ui.T("correctionResultUnknown");
            }
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or System.Text.Json.JsonException)
        { status.Text = Ui.T("correctionResultUnknown"); }
        finally { busy = false; send.IsEnabled = !sent; if (!sent) send.Text = Ui.T("correctionRetry"); }
    }
    private static string FieldKey(string kind, string id) => (kind, id) switch
    {
        ("restaurant", "name") => "correctionFieldName",
        ("restaurant", "ingredients") => "correctionFieldIngredients",
        ("restaurant", "location") => "correctionFieldLocation",
        ("restaurant", "source") => "correctionFieldSource",
        ("restaurant", "other") => "correctionFieldOther",
        (_, "name") => "correctionFieldProductName",
        (_, "ingredients") => "correctionFieldProductIngredients",
        (_, "assessment") => "correctionFieldAssessment",
        (_, "source") => "correctionFieldSource",
        _ => "correctionFieldOther"
    };
    private static string StatusLabel(string status) => Ui.T(status switch
    {
        "pending" => "correctionReviewPending", "needs_info" => "correctionNeedsInfo",
        "accepted" => "correctionAccepted", "rejected" => "correctionRejected", _ => "correctionStatusUnknown"
    });
    private static string TranslateValidation(string error) => Ui.T(error switch
    {
        "Gönderim kimliği eksik. Formu tekrar açın." => "correctionMissingId",
        "Geçersiz ürün veya yemek bağlantısı." => "correctionInvalidTarget",
        "Düzeltilecek alanı seçin." => "correctionSelectField",
        "Önerinizi 10–2.000 karakterle açıklayın." => "correctionLengthError",
        "Kaynak için kullanıcı adı/şifre içermeyen, en fazla 1.000 karakterlik https bağlantısı girin." => "correctionUrlError",
        _ => error
    });
    private sealed class Result
    {
        public string Message { get; set; } = "";
        public CorrectionReceipt? Receipt { get; set; }
    }
}
