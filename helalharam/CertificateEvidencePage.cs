using System.Net.Http.Json;
using System.Globalization;
using HelalRehber.Shared;
namespace helalharam;
public sealed class CertificateEvidencePage:ContentPage
{
#if ANDROID
    private const string BaseUrl="http://10.0.2.2:5088/";
#else
    private const string BaseUrl="http://localhost:5088/";
#endif
    private readonly HttpClient client=new(new HttpClientHandler {UseCookies=true,AllowAutoRedirect=false}){BaseAddress=new Uri(BaseUrl),Timeout=TimeSpan.FromSeconds(60)};
    private readonly Entry name=new(){Placeholder=Ui.T("certificateName"),MaxLength=160}, reference=new(){Placeholder=Ui.T("certificateReference"),MaxLength=100},number=new(){Placeholder=Ui.T("certificateNumber"),MaxLength=100},url=new(){Placeholder=Ui.T("certificateSourceUrl"),Keyboard=Keyboard.Url,MaxLength=1000},from=new(){Placeholder=Ui.T("certificateValidFrom"),MaxLength=10},until=new(){Placeholder=Ui.T("certificateValidUntil"),MaxLength=10};
    private readonly Editor scope=new(){Placeholder=Ui.T("certificateScope"),MaxLength=1000,HeightRequest=90},notes=new(){Placeholder=Ui.T("certificateNotes"),MaxLength=2000,HeightRequest=70};
    private readonly Picker kind=new(){Title=Ui.T("certificateKind"),ItemsSource=new[]{Ui.T("certificateProductKind"),Ui.T("certificateRestaurantKind")},SelectedIndex=0},issuer=new(){Title=Ui.T("certificateIssuer")};
    private readonly CheckBox consent=new();private readonly Label status=new(),fileLabel=new(){Text=Ui.T("certificateNoFile")};
    private readonly Image preview=new(){HeightRequest=200,Aspect=Aspect.AspectFit,IsVisible=false};
    private bool visible;private string[] issuerCodes=[];
    private readonly Guid submission=Guid.NewGuid();private byte[]? bytes;private string fileName="";private bool busy,saved;private CancellationTokenSource lifetime=new();
    public CertificateEvidencePage()
    {
        Title=Ui.T("certificateTitle");FlowDirection=Ui.Direction;
        var stack=new VerticalStackLayout {Padding=20,Spacing=12,FlowDirection=Ui.Direction};
        stack.Add(new Label {Text=Ui.T("certificateQuickHeading"),FontSize=24,FontAttributes=FontAttributes.Bold});
        stack.Add(new Label {Text=Ui.T("certificateQuickInfo")});
        var labelNow=new Button {Text=Ui.T("certificateReadIngredients")};labelNow.Clicked+=async(_,_)=>{if(!busy)await Navigation.PushAsync(new OcrPage());};stack.Add(labelNow);
        var menuNow=new Button {Text=Ui.T("certificateReadMenu")};menuNow.Clicked+=async(_,_)=>{if(!busy)await Navigation.PushAsync(new OcrPage(1));};stack.Add(menuNow);
        stack.Add(new Label {Text=Ui.T("certificateOfficialHeading"),FontSize=24,FontAttributes=FontAttributes.Bold});
        stack.Add(new Label {Text=Ui.T("certificateAuthoritiesWarning")});
        foreach(var a in CertificateAuthorities.All){var button=new Button {Text=a.Id+" · "+Ui.T(RegionKey(a.Id))};button.Clicked+=async(_,_)=>{try{await Browser.Default.OpenAsync(a.Url,BrowserLaunchMode.SystemPreferred);}catch{status.Text=Ui.T("certificateSourceOpenError");}};stack.Add(button);}
        stack.Add(new Label {Text=Ui.T("certificateReviewHeading"),FontSize=22,FontAttributes=FontAttributes.Bold});
        stack.Add(new Label {Text=Ui.T("certificatePrivacy")});
        issuerCodes=CertificateAuthorities.All.Where(x=>x.Id!="HAK").Select(x=>x.Id).Append("OTHER").ToArray();
        issuer.ItemsSource=issuerCodes.Select(x=>x=="OTHER"?Ui.T("certificateOtherIssuer"):x).ToArray();issuer.SelectedIndex=0;
        foreach(var view in new View[]{kind,name,reference,issuer,number,scope,from,until,url,notes})stack.Add(view);
        var camera=new Button {Text=Ui.T("certificateCapture")};camera.Clicked+=async(_,_)=>await CaptureAsync();stack.Add(camera);
        stack.Add(new Label {Text=Ui.T("certificatePreviewNote")});
        var pick=new Button {Text=Ui.T("certificateChooseFile")};pick.Clicked+=async(_,_)=>await PickAsync();stack.Add(pick);stack.Add(fileLabel);stack.Add(preview);
        var clear=new Button {Text=Ui.T("certificateRemoveFile")};clear.Clicked+=(_,_)=>{if(busy||saved)return;bytes=null;fileName="";preview.Source=null;preview.IsVisible=false;fileLabel.Text=Ui.T("certificateFileRemoved");};stack.Add(clear);
        stack.Add(new Label {Text=Ui.T("certificateConsent")});stack.Add(consent);
        var send=new Button {Text=Ui.T("certificateSend")};send.Clicked+=async(_,_)=>{if(busy||saved)return;send.IsEnabled=false;await SendAsync();send.IsEnabled=!saved;};stack.Add(send);stack.Add(status);
        var close=new Button {Text=Ui.T("close")};close.Clicked+=async(_,_)=>await Navigation.PopModalAsync();stack.Add(close);Content=new ScrollView {Content=stack};
    }
    protected override void OnDisappearing(){visible=false;lifetime.Cancel();base.OnDisappearing();}
    protected override void OnAppearing(){base.OnAppearing();visible=true;if(lifetime.IsCancellationRequested){lifetime.Dispose();lifetime=new();}}
    private void SelectEvidence(byte[] selected,string selectedName)
    {
        bytes=selected;fileName=selectedName;fileLabel.Text=Ui.F("certificateFileSummary",fileName,bytes.Length);
        var image=CertificateEvidenceRules.Mime(selected)?.StartsWith("image/")==true;
        preview.Source=image?ImageSource.FromStream(()=>new MemoryStream(selected,writable:false)):null;preview.IsVisible=image;
    }
    private async Task CaptureAsync()
    {
        if(busy||saved)return;busy=true;
        try {
            if(!MediaPicker.Default.IsCaptureSupported){status.Text=Ui.T("certificateCameraUnavailable");return;}
            var photo=await MediaPicker.Default.CapturePhotoAsync(new MediaPickerOptions {Title=Ui.T("certificateCapture")});
            if(photo is null||!visible)return;
            var token=lifetime.Token;
            var selected=await OcrImage.ReadAsync(photo,token);token.ThrowIfCancellationRequested();
            if(selected.Length>CertificateEvidenceRules.MaxFileBytes){status.Text=Ui.T("certificatePhotoTooLarge");return;}
            var mime=CertificateEvidenceRules.Mime(selected);
            if(mime is not ("image/jpeg" or "image/png")){status.Text=Ui.T("certificatePhotoType");return;}
            SelectEvidence(selected,"sertifika-fotograf"+(mime=="image/png"?".png":".jpg"));
            status.Text=Ui.T("certificatePhotoReady");
        }catch(PermissionException){status.Text=Ui.T("certificateCameraPermission");}
        catch(OperationCanceledException){}
        catch(InvalidDataException ex){status.Text=ex.Message;}
        catch(Exception){status.Text=Ui.T("certificatePhotoFailed");}
        finally{busy=false;}
    }
    private async Task PickAsync()
    {
        if(busy||saved)return;busy=true;
        try {
            var file=await FilePicker.Default.PickAsync(new PickOptions {PickerTitle=Ui.T("certificateFilePickerTitle"),FileTypes=new FilePickerFileType(new Dictionary<DevicePlatform,IEnumerable<string>>{{DevicePlatform.Android,new[]{"application/pdf","image/png","image/jpeg"}},{DevicePlatform.WinUI,new[]{".pdf",".png",".jpg",".jpeg"}},{DevicePlatform.iOS,new[]{"com.adobe.pdf","public.png","public.jpeg"}},{DevicePlatform.MacCatalyst,new[]{"com.adobe.pdf","public.png","public.jpeg"}}})});
            if(file is null||!visible)return;await using var stream=await file.OpenReadAsync();using var buffer=new MemoryStream();var chunk=new byte[65536];int read;
            while((read=await stream.ReadAsync(chunk,lifetime.Token))>0){if(buffer.Length+read>CertificateEvidenceRules.MaxFileBytes){status.Text=Ui.T("certificateFileTooLarge");return;}buffer.Write(chunk,0,read);}
            var selected=buffer.ToArray();if(CertificateEvidenceRules.Mime(selected) is null){status.Text=Ui.T("certificateFileType");return;}
            SelectEvidence(selected,Path.GetFileName(file.FileName));
        }catch(OperationCanceledException){}catch(Exception){status.Text=Ui.T("certificateFileReadError");}finally{busy=false;}
    }
    private async Task SendAsync()
    {
        busy=true;
        try {
            DateOnly? start=null,end=null;
            if(!string.IsNullOrWhiteSpace(from.Text)){if(!DateOnly.TryParseExact(from.Text,"yyyy-MM-dd",CultureInfo.InvariantCulture,DateTimeStyles.None,out var date)){status.Text=Ui.T("certificateDateFromError");return;}start=date;}
            if(!string.IsNullOrWhiteSpace(until.Text)){if(!DateOnly.TryParseExact(until.Text,"yyyy-MM-dd",CultureInfo.InvariantCulture,DateTimeStyles.None,out var date)){status.Text=Ui.T("certificateDateUntilError");return;}end=date;}
            var input=new CertificateEvidenceInput {SubmissionId=submission,Kind=kind.SelectedIndex==0?"product":"restaurant",Name=name.Text??"",Reference=reference.Text??"",Issuer=issuer.SelectedIndex>=0?issuerCodes[issuer.SelectedIndex]:"",Number=number.Text??"",Scope=scope.Text??"",SourceUrl=url.Text??"",Notes=notes.Text??"",ValidFrom=start,ValidUntil=end,Consent=consent.IsChecked};
            var errors=CertificateEvidenceRules.Validate(input);if(bytes is null&&input.SourceUrl.Length==0)errors.Add("Belge dosyası veya kaynak bağlantısı ekleyin.");if(errors.Count>0){status.Text=string.Join("\n",errors.Select(TranslateValidation));return;}
            status.Text=Ui.T("certificateSending");var af=await client.GetFromJsonAsync<TokenResult>("api/certificates/form-token",lifetime.Token);
            using var form=new MultipartFormDataContent();
            foreach(var pair in new Dictionary<string,string>{{"SubmissionId",submission.ToString()},{"Kind",input.Kind},{"Name",input.Name},{"Reference",input.Reference},{"Issuer",input.Issuer},{"Number",input.Number},{"Scope",input.Scope},{"SourceUrl",input.SourceUrl},{"Notes",input.Notes},{"ValidFrom",start?.ToString("yyyy-MM-dd")??""},{"ValidUntil",end?.ToString("yyyy-MM-dd")??""},{"Consent",input.Consent?"true":"false"}})form.Add(new StringContent(pair.Value),pair.Key);
            if(bytes is not null)form.Add(new ByteArrayContent(bytes),"File",fileName);
            using var request=new HttpRequestMessage(HttpMethod.Post,"api/certificates/submissions"){Content=form};request.Headers.Add(af!.Header,af.Token);
            using var response=await client.SendAsync(request,lifetime.Token);var result=await response.Content.ReadFromJsonAsync<SubmitResult>(lifetime.Token);
            status.Text=response.StatusCode switch {System.Net.HttpStatusCode.Created=>Ui.T("certificateSubmissionSaved"),System.Net.HttpStatusCode.OK=>Ui.T("certificateAlreadySaved"),System.Net.HttpStatusCode.Conflict=>Ui.T("certificateSubmissionConflict"),System.Net.HttpStatusCode.TooManyRequests=>Ui.T("certificateRetryLater"),System.Net.HttpStatusCode.ServiceUnavailable=>Ui.T("certificateUploadUnavailable"),System.Net.HttpStatusCode.BadRequest=>Ui.T("certificateRequestRejected"),_=>Ui.T("certificateServerError")};
            if(response.IsSuccessStatusCode){saved=true;if(result?.Id is { } receipt)status.Text+="\n"+Ui.F("certificateSubmissionId",receipt);bytes=null;preview.Source=null;preview.IsVisible=false;}
        }catch(OperationCanceledException){status.Text=Ui.T("certificateSendInterrupted");}catch(Exception){status.Text=Ui.T("certificateServerError");}finally{busy=false;}
    }
    private static string RegionKey(string id)=>id switch {"TSE"=>"certificateRegionTurkey","HAK"=>"certificateRegionInternational","JAKIM"=>"certificateRegionMalaysia","MUIS"=>"certificateRegionSingapore","BPJPH"=>"certificateRegionIndonesia","DHCE"=>"certificateRegionIrelandInternational","IFANCA"=>"certificateRegionUsInternational",_=>"certificateRegionInternational"};
    private static string TranslateValidation(string error)=>Ui.T(error switch {
        "Gönderim kimliği eksik; formu yeniden açın."=>"certificateValidationId",
        "Ürün veya restoran türünü seçin."=>"certificateValidationKind",
        "Ürün/işletme adı 2–160 karakter olmalı."=>"certificateValidationName",
        "Barkod/kayıt referansı en fazla 100 karakter olabilir."=>"certificateValidationReference",
        "Belgeyi düzenleyen kuruluşu seçin."=>"certificateValidationIssuer",
        "Sertifika numarası 2–100 karakter olmalı."=>"certificateValidationNumber",
        "Ürün/üretim yeri/şube kapsamını 3–1.000 karakterle yazın."=>"certificateValidationScope",
        "Not en fazla 2.000 karakter olabilir."=>"certificateValidationNotes",
        "Kaynak bağlantısı geçerli https adresi olmalı; kullanıcı bilgisi/özel port içermemeli."=>"certificateValidationUrl",
        "Belge başlangıcı bitişten sonra olamaz."=>"certificateValidationDateRange",
        "Belgeyi paylaşma ve yalnız yönetici tarafından incelenme onayını verin."=>"certificateValidationConsent",
        "Belge dosyası veya kaynak bağlantısı ekleyin."=>"certificateFileOrSourceRequired",
        _=>error
    });
    private sealed record TokenResult(string Token,string Header);
    private sealed record SubmitResult(string Message,Guid? Id);
}
