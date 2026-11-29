using System.Net.Http.Json;
using HelalRehber.Shared;
namespace helalharam;
public sealed class TranslationPage : ContentPage
{
    private readonly HttpClient client=new() { Timeout=TimeSpan.FromSeconds(300),
#if ANDROID
        BaseAddress=new Uri("http://10.0.2.2:5088/")
#else
        BaseAddress=new Uri("http://localhost:5088/")
#endif
    };
    private readonly Editor text=new() { HeightRequest=220, Placeholder=Ui.T("translationTextPlaceholder") };
    private readonly Picker source=new() { Title=Ui.T("translationSource") };
    private readonly Picker target=new() { Title=Ui.T("translationTarget") };
    private readonly Picker mode=new() { Title=Ui.T("translationMode"), ItemsSource=new[]{Ui.T("translationLabelMode"),Ui.T("translationMenuMode")}, SelectedIndex=0 };
    private readonly CheckBox reviewed=new(), consent=new();
    private readonly Button send=new() { Text=Ui.T("translationSend"), IsEnabled=false };
    private readonly Button reload=new() { Text=Ui.T("translationReload") };
    private readonly Label status=new();
    private readonly VerticalStackLayout results=new() { Spacing=12 };
    private TranslationOptions? options;
    private readonly string initialLanguage;
    private CancellationTokenSource lifetime=new();
    private bool visible,busy,loaded;
    public TranslationPage(string original="",string sourceLanguage="auto",int selectedMode=0)
    {
        Title=Ui.T("translationTitle"); FlowDirection=Ui.Direction;initialLanguage=sourceLanguage=="zh-Hans" ? "zh" : sourceLanguage;
        text.Text=original; mode.SelectedIndex=selectedMode;
        var body=new VerticalStackLayout { Padding=22,Spacing=14,FlowDirection=Ui.Direction };
        body.Add(new Label { Text=Ui.T("translationHeading"),FontSize=24 });
        body.Add(new Label { Text=Ui.T("translationIntro") });
        body.Add(mode);body.Add(text);body.Add(source);body.Add(target);
        var reviewRow=new VerticalStackLayout { FlowDirection=Ui.Direction };reviewRow.Add(new Label { Text=Ui.T("translationReview") });reviewRow.Add(reviewed);body.Add(reviewRow);
        var consentRow=new VerticalStackLayout { FlowDirection=Ui.Direction };consentRow.Add(new Label { Text=Ui.T("translationConsent") });consentRow.Add(consent);body.Add(consentRow);
        body.Add(status);body.Add(reload);body.Add(send);body.Add(results);
        var close=new Button { Text=Ui.T("close") };close.Clicked+=async(_,_)=>{if(Navigation.NavigationStack.Count>1)await Navigation.PopAsync();else await Navigation.PopModalAsync();};body.Add(close);
        Content=new ScrollView { Content=body,FlowDirection=Ui.Direction };
        text.TextChanged+=(_,_)=>{reviewed.IsChecked=false;consent.IsChecked=false;results.Clear();};
        source.SelectedIndexChanged+=(_,_)=>{reviewed.IsChecked=false;results.Clear();};
        target.SelectedIndexChanged+=(_,_)=>results.Clear();mode.SelectedIndexChanged+=(_,_)=>results.Clear();
        send.Clicked+=async(_,_)=>await TranslateAsync();reload.Clicked+=async(_,_)=>await LoadAsync();
    }
    protected override async void OnAppearing(){base.OnAppearing();visible=true;if(lifetime.IsCancellationRequested){lifetime.Dispose();lifetime=new();}if(!loaded)await LoadAsync();}
    protected override void OnDisappearing(){visible=false;lifetime.Cancel();base.OnDisappearing();}
    private void SetBusy(bool value){busy=value;send.IsEnabled=!value&&options?.Configured==true&&options.Languages.Count>0;reload.IsEnabled=!value;text.IsEnabled=source.IsEnabled=target.IsEnabled=mode.IsEnabled=reviewed.IsEnabled=consent.IsEnabled=!value;}
    private async Task LoadAsync()
    {
        if(busy)return;SetBusy(true);var token=lifetime.Token;
        try
        {
            options=await client.GetFromJsonAsync<TranslationOptions>("api/translation/options",token);token.ThrowIfCancellationRequested();
            if(options is null)throw new InvalidDataException();
            source.ItemsSource=new[]{Ui.T("translationAutoDetect")}.Concat(options.Languages.Select(x=>$"{x.NativeName} ({x.Code})")).ToArray();
            target.ItemsSource=options.Languages.Select(x=>$"{x.NativeName} ({x.Code})").ToArray();
            source.SelectedIndex=options.Languages.FindIndex(x=>x.Code==initialLanguage)+1;
            target.SelectedIndex=options.Languages.Count==0 ? -1 : Math.Max(0,options.Languages.FindIndex(x=>x.Code==Ui.Language));
            loaded=options.Languages.Count>0;
            status.Text=!options.Configured ? Ui.T("translationNotConfigured") : !loaded ? Ui.T("translationNoLanguages") : Ui.F("translationProviderReady",options.Provider);
        }
        catch(OperationCanceledException){if(visible)status.Text=Ui.T("translationLanguageRequestFailed");}
        catch(Exception){if(visible)status.Text=Ui.T("translationNoLanguages");}
        finally{SetBusy(false);}
    }
    private async Task TranslateAsync()
    {
        if(busy||options is null)return;
        var input=new TranslationInput { Text=text.Text??"",SourceLanguage=source.SelectedIndex<=0 ? "auto" : options.Languages[source.SelectedIndex-1].Code,TargetLanguage=target.SelectedIndex<0 ? "" : options.Languages[target.SelectedIndex].Code,Mode=mode.SelectedIndex==1?"menu":"label",ReviewedSource=reviewed.IsChecked,CloudConsent=consent.IsChecked };
        var errors=TranslationRules.Validate(input);if(errors.Count>0){status.Text=string.Join("\n",errors.Select(TranslateValidation));return;}
        SetBusy(true);results.Clear();var token=lifetime.Token;
        try
        {
            using var response=await client.PostAsJsonAsync("api/translation",input,token);token.ThrowIfCancellationRequested();
            if(response.StatusCode==System.Net.HttpStatusCode.TooManyRequests){status.Text=Ui.T("translationQuotaReached");return;}
            var result=await response.Content.ReadFromJsonAsync<Result>(cancellationToken:token);token.ThrowIfCancellationRequested();
            status.Text=TranslateResultMessage(result?.Message, response.StatusCode);
            if(!response.IsSuccessStatusCode||result?.Document is not { } doc)return;
            foreach(var warning in doc.Warnings)results.Add(new Label { Text=TranslateWarning(warning),FlowDirection=Ui.Direction });
            results.Add(new Label { Text=Ui.T("translationOriginal"),FontAttributes=FontAttributes.Bold });
            var originalDirection=options.Languages.FirstOrDefault(x=>x.Code==doc.SourceLanguage)?.Direction=="rtl"?FlowDirection.RightToLeft:FlowDirection.LeftToRight;
            results.Add(new Label { Text=doc.OriginalText,FlowDirection=originalDirection });
            results.Add(new Label { Text=Ui.F("translationMachine",doc.SourceLanguage,doc.TargetLanguage,doc.Provider),FontAttributes=FontAttributes.Bold });
            results.Add(new Label { Text=doc.TranslatedText,FlowDirection=doc.Direction=="rtl"?FlowDirection.RightToLeft:FlowDirection.LeftToRight });
            results.Add(new Label {Text=Ui.T("translationOriginalFilters"),FontAttributes=FontAttributes.Bold});
            await DeviceFoodPreferences.AppendAsync(this,results,doc.OriginalText,doc.SourceLanguage);token.ThrowIfCancellationRequested();
            results.Add(new Label {Text=Ui.T("translationTranslatedFilters"),FontAttributes=FontAttributes.Bold});
            await DeviceFoodPreferences.AppendAsync(this,results,doc.TranslatedText,doc.TargetLanguage);token.ThrowIfCancellationRequested();
            if(doc.OriginalAssessment is { } originalAssessment)
            {
                results.Add(new Label { Text=Ui.T("translationOriginalAssessment"),FontAttributes=FontAttributes.Bold });
                results.Add(new Label { Text=originalAssessment.Status+" · "+originalAssessment.Summary });
                foreach(var finding in originalAssessment.Findings)results.Add(new Label { Text=$"{finding.Ingredient} · {finding.MatchedText}\n{finding.Reason}\n{finding.SourceUrl}" });
            }
            if(doc.TranslationPrecheck is { } check)
            {
                results.Add(new Label { Text=Ui.T("translationPrecheck"),FontAttributes=FontAttributes.Bold });
                if(doc.PrecheckLanguage!=doc.TargetLanguage){results.Add(new Label { Text=Ui.F("translationExtraText",doc.PrecheckLanguage) });results.Add(new Label { Text=doc.PrecheckText,FlowDirection=FlowDirection.LeftToRight });}
                foreach(var severity in new[]{"restricted","uncertain"})
                {
                    results.Add(new Label { Text=Ui.T(severity=="restricted"?"translationRestrictedFindings":"translationUncertainFindings"),FontAttributes=FontAttributes.Bold });
                    var findings=check.Findings.Where(x=>x.Severity==severity).ToList();
                    if(findings.Count==0)results.Add(new Label { Text=Ui.T("translationNoMatches") });
                    foreach(var finding in findings)results.Add(new Label { Text=$"{finding.Ingredient} · {finding.MatchedText}\n{finding.Reason}\n{finding.SourceTitle}\n{finding.SourceUrl}" });
                }
            }
            if(doc.Mode=="menu")results.Add(new Label { Text=Ui.T("translationMenuDisclaimer") });
        }
        catch(OperationCanceledException){if(visible)status.Text=Ui.T("translationTimeout");}
        catch(Exception){if(visible)status.Text=Ui.T("translationRequestFailed");}
        finally{SetBusy(false);}
    }
    private static string TranslateValidation(string error)=>Ui.T(error switch {
        "1–12.000 karakter metin girin. Metin otomatik kısaltılmaz."=>"translationInvalidCharacters",
        "OCR metnini fotoğrafla karşılaştırıp kontrol edin."=>"translationCheckSource",
        "Metnin sunucunun bilgisayarındaki yerel çeviri servisine gönderilmesini onaylayın."=>"translationConsentRequired",
        "Etiket veya menü türünü seçin."=>"translationChooseMode",
        "Kaynak ve hedef dili seçin."=>"translationChooseLanguages",
        _=>error
    });
    private static string TranslateResultMessage(string? message,System.Net.HttpStatusCode status)=>message switch {
        "Metin çevrildi; özgün metinle karşılaştırın."=>Ui.T("translationSuccess"),
        "Kaynak dil algılanamadı. Dili elle seçin."=>Ui.T("translationSourceDetectPrompt"),
        "Otomatik dil algılama belirsiz. Kaynak dili elle seçip tekrar deneyin."=>Ui.T("translationSourceUncertain"),
        "Bu dil çifti için yerel çeviri modeli yüklü değil. Başka dil seçin veya gerekli modeli yükleyin."=>Ui.T("translationPairUnavailable"),
        "Yerel çeviri servisi isteği tamamlayamadı. Özgün metin korunuyor."=>Ui.T("translationGatewayFailed"),
        "Çeviri isteği zaman aşımına uğradı. Metniniz korunuyor; tekrar deneyin."=>Ui.T("translationTimeout"),
        _ when status==System.Net.HttpStatusCode.OK=>Ui.T("translationSuccess"),
        _=>Ui.T("translationFailedPreserved")
    };
    private static string TranslateWarning(string warning)
    {
        if(warning.StartsWith("Eksik çeviri olasılığı: ",StringComparison.Ordinal))
        {
            var start="Eksik çeviri olasılığı: ".Length;var end=warning.IndexOf(". Bu sözcükler",start,StringComparison.Ordinal);
            var terms=end>start?warning[start..end]:"";
            return Ui.F("translationWarningRetained",terms);
        }
        return warning switch {
            "Makine çevirisi hatalı veya eksik olabilir. İçindekilerin tamamını, alerjen ve eser miktar uyarılarını özgün etiketle karşılaştırın. Bu çıktı helal onayı veya alerjen güvenliği garantisi değildir."=>Ui.T("translationWarningGeneral"),
            "Yalnız girdiğiniz/okuttuğunuz metin çevrildi; fotoğrafta okunmayan ya da kadraj dışında kalan bölüm çevrilmiş sayılmaz."=>Ui.T("translationWarningPartial"),
            "Özgün metindeki bazı E kodları çeviride eşleşmedi. Kodları etiketten ayrıca doğrulayın."=>Ui.T("translationWarningCodes"),
            "Çeviri üzerinde ön kontrol: bulgular makine çevirisine dayanır, gerçek bileşen/kaynak özgün etiketten doğrulanmalıdır. Bulgu olmaması uygunluk veya alerjen yokluğu değildir."=>Ui.T("translationWarningPrecheck"),
            "Seçilen hedef dil için içerik kuralları olmadığından ek İngilizce çeviri ön kontrolde kullanıldı. Bu ikinci metin ayrıca gösterilir ve karakter kotasına dahildir."=>Ui.T("translationWarningEnglishCheck"),
            "Otomatik dil algılama belirsiz. Kaynak dili elle doğrulayın; özgün metin için değerlendirme yapılmadı."=>Ui.T("translationWarningLowDetection"),
            _=>warning
        };
    }
    private sealed class Result { public string Message{get;set;}="";public Document? Document{get;set;} }
    private sealed class Document { public string OriginalText{get;set;}="";public string TranslatedText{get;set;}="";public string SourceLanguage{get;set;}="";public string TargetLanguage{get;set;}="";public string Provider{get;set;}="";public string Direction{get;set;}="ltr";public string Mode{get;set;}="label";public List<string> Warnings{get;set;}=[];public string PrecheckText{get;set;}="";public string PrecheckLanguage{get;set;}="";public Assessment? OriginalAssessment{get;set;}public Assessment? TranslationPrecheck{get;set;} }
    private sealed class Assessment { public string Status{get;set;}="";public string Summary{get;set;}="";public List<Finding> Findings{get;set;}=[]; }
    private sealed class Finding { public string Ingredient{get;set;}="";public string MatchedText{get;set;}="";public string Severity{get;set;}="";public string Reason{get;set;}="";public string SourceTitle{get;set;}="";public string SourceUrl{get;set;}=""; }
}
