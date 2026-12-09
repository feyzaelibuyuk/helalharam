namespace helalharam;

public sealed class HomePage : TabbedPage
{
    private readonly Color green = Color.FromArgb("#166456");

    public HomePage()
    {
        Title = "Helal Rehber";
        FlowDirection = Ui.Direction;
        BarBackgroundColor = Colors.White;
        BarTextColor = Color.FromArgb("#1D342C");
        SelectedTabColor = green;
        UnselectedTabColor = Color.FromArgb("#71867B");
        Microsoft.Maui.Controls.PlatformConfiguration.AndroidSpecific.TabbedPage.SetToolbarPlacement(this,
            Microsoft.Maui.Controls.PlatformConfiguration.AndroidSpecific.ToolbarPlacement.Bottom);
        Microsoft.Maui.Controls.PlatformConfiguration.AndroidSpecific.TabbedPage.SetIsSwipePagingEnabled(this, false);
        AddTab(new MainPage { Title = Ui.T("catalog") }, "nav_catalog.png");
        AddTab(new FavoritesPage { Title = Ui.T("favorites") }, "nav_favorites.png");
        AddTab(Menu(), "nav_menu.png");
        AddTab(Community(), "nav_community.png");
        AddTab(Profile(), "nav_profile.png");
    }

    private void AddTab(ContentPage page, string icon)
    {
        page.IconImageSource = icon;
        Children.Add(page);
    }
    private Border Group(string title, params View[] views)
    {
        var content = new VerticalStackLayout { Spacing = 12 };
        content.Add(new Label { Text = title, FontSize = 19, FontAttributes = FontAttributes.Bold, TextColor = green });
        foreach(var view in views) content.Add(view);
        return new Border { Content = content, Padding = 16, BackgroundColor = Colors.White,
            Stroke = Color.FromArgb("#DFE7DF"), StrokeThickness = 1,
            StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 18 } };
    }

    private ContentPage Page(string title, VerticalStackLayout stack) => new()
    {
        Title = title, BackgroundColor = Color.FromArgb("#F4F7F2"), FlowDirection = Ui.Direction,
        Content = new ScrollView { Content = stack }
    };
    private VerticalStackLayout Stack(string heading, string description) => new()
    {
        Padding = 22, Spacing = 16,
        Children = { new Label { Text = heading, FontSize = 27, FontAttributes = FontAttributes.Bold, TextColor = green }, Text(description) }
    };
    private static Label Text(string value) => new() { Text = value, FontSize = 16, TextColor = Color.FromArgb("#243B35") };
    private Button Action(string title, EventHandler handler)
    {
        var button = new Button { Text = title, BackgroundColor = green, TextColor = Colors.White, CornerRadius = 12 };
        button.Clicked += handler;
        return button;
    }

    private ContentPage Menu()
    {
        var stack = Stack(Ui.T("menuHeading"), Ui.T("menuIntro"));
        var input = new Editor { Placeholder = Ui.T("menuExample"), HeightRequest = 130 };
        var menuAllergens = new VerticalStackLayout { Spacing = 10 };
        var output = Text("");
        stack.Add(Action(Ui.T("menuNearby"), async (_, _) => await Navigation.PushModalAsync(new NavigationPage(new TravelPage()))));
        stack.Add(Action(Ui.T("menuReadPhoto"), async (_, _) => await Navigation.PushModalAsync(new NavigationPage(new OcrPage(1)))));
        stack.Add(Action(Ui.T("menuQuestionCards"), async (_, _) => await Navigation.PushModalAsync(new NavigationPage(new QuestionCardsPage()))));
        var sourceLanguages = new[] { (Name: "Türkçe", Code: "tr"), (Name: "English", Code: "en"), (Name: "Français", Code: "fr"), (Name: "Deutsch", Code: "de"), (Name: Ui.T("menuSourceOther"), Code: "other") };
        var defaultSource = Ui.Language switch { "tr" => "tr", "en" => "en", _ => "other" };
        var sourceLanguage = new Picker { Title = Ui.T("menuSourceLanguage"), ItemsSource = sourceLanguages.Select(x => x.Name).ToArray(), SelectedIndex = Array.FindIndex(sourceLanguages, x => x.Code == defaultSource) };
        stack.Add(sourceLanguage);
        stack.Add(input);
        stack.Add(Action(Ui.T("menuPrepareQuestions"), async (_, _) =>
        {
            var value = input.Text?.Trim() ?? "";
            menuAllergens.Clear();
            if (value.Length == 0) { output.Text = Ui.T("menuEnterText"); return; }
            var selectedSource = sourceLanguage.SelectedIndex >= 0 ? sourceLanguages[sourceLanguage.SelectedIndex].Code : "other";
            await DeviceFoodPreferences.AppendAsync(this, menuAllergens, value, selectedSource);
            var suggestions = MenuQuestions.Prepare(value, selectedSource);
            output.Text = Ui.T("menuQuestionsTurkishNote") + "\n\n" + suggestions;
        }));
        stack.Add(menuAllergens);
        stack.Add(output);
        return Page(Ui.T("menu"), stack);
    }

    private ContentPage Community()
    {
        var stack = Stack(Ui.T("community"), Ui.T("communityIntro"));
        stack.Add(Action(Ui.T("communityPostsButton"), async (_, _) => await Navigation.PushModalAsync(new NavigationPage(new CommunityPage()))));
        stack.Add(Action(Ui.T("notifications"), async (_, _) => await Navigation.PushModalAsync(new NavigationPage(new CommunityPage(true)))));
        var local = new VerticalStackLayout { Spacing = 12, IsVisible = false };
        stack.Add(Action(Ui.T("communityLocalDraftButton"), (_, _) => local.IsVisible = !local.IsVisible));
        local.Add(Text(Ui.T("communityLocalOnlyNote")));
        stack.Add(local);
        var shop = new Entry { Placeholder = Ui.T("communityShop") };
        var dish = new Entry { Placeholder = Ui.T("communityDish") };
        var date = new DatePicker { Date = DateTime.Today, MaximumDate = DateTime.Today };
        var question = new Entry { Placeholder = Ui.T("communityQuestion") };
        var answer = new Editor { Placeholder = Ui.T("communityAnswer"), HeightRequest = 100 };
        var source = new Entry { Placeholder = Ui.T("communitySource") };
        var saved = Text(Preferences.Default.Get("communityDraft", Ui.T("communityNoDraft")));
        foreach (var view in new View[] { shop, dish, date, question, answer, source }) local.Add(view);
        local.Add(Action(Ui.T("communitySaveLocal"), (_, _) =>
        {
            if (new[] { shop.Text, dish.Text, question.Text, answer.Text }.Any(string.IsNullOrWhiteSpace))
            { saved.Text = Ui.T("communityRequired"); return; }
            saved.Text = Ui.F("communitySavedFormat", shop.Text ?? "", dish.Text ?? "", date.Date, question.Text ?? "", answer.Text ?? "", source.Text ?? "");
            Preferences.Default.Set("communityDraft", saved.Text);
        }));
        local.Add(Action(Ui.T("communityDeleteLocal"), (_, _) => { Preferences.Default.Remove("communityDraft"); saved.Text = Ui.T("communityDeleted"); }));
        local.Add(saved);
        return Page(Ui.T("community"), stack);
    }

    private ContentPage Profile()
    {
        var stack = Stack(Ui.T("profileHeading"), Ui.T("profileIntro"));
        stack.Add(Group(Ui.T("profileDietGroup"), Text(Ui.T("profileLimit")),
            Action(Ui.T("profileAllergenSettings"), async (_, _) => await Navigation.PushModalAsync(new NavigationPage(new FoodPreferencesPage())))));
        stack.Add(Group(Ui.T("profileExploreGroup"),
            Action(Ui.T("ecodesNav"), async (_, _) => await Navigation.PushModalAsync(new NavigationPage(new ECodeGlossaryPage()))),
            Action(Ui.T("profileTranslation"), async (_, _) => await Navigation.PushModalAsync(new NavigationPage(new TranslationPage()))),
            Action(Ui.T("profileTravel"), async (_, _) => await Navigation.PushModalAsync(new NavigationPage(new TravelPage()))),
            Action(Ui.T("profileCertificates"), async (_, _) => await Navigation.PushModalAsync(new NavigationPage(new CertificateEvidencePage())))));
        stack.Add(Group(Ui.T("notifications"),
            Text(Ui.T("profileNotificationInfo")),
            Action(Ui.T("profileReviewNotifications"), async (_, _) => await Navigation.PushModalAsync(new NavigationPage(new CommunityPage(true))))));
        var uiLanguage = new Picker { Title = Ui.T("language"), ItemsSource = new[] { "Türkçe", "English", "العربية" }, SelectedIndex = Array.IndexOf(HelalRehber.Shared.UiCatalog.Languages, Ui.Language) };
        var apply = Action(Ui.T("applyLanguage"), async (_, _) => {
            if (uiLanguage.SelectedIndex < 0) return;
            if (!await DisplayAlertAsync(Ui.T("confirmLanguage"), Ui.T("languageNote"), Ui.T("apply"), Ui.T("cancel"))) return;
            Preferences.Default.Set("ui-language", HelalRehber.Shared.UiCatalog.Languages[uiLanguage.SelectedIndex]);
            if (Window is { } window) { var home = new HomePage(); home.CurrentPage = home.Children.Last(); window.Page = home; }
        });
        stack.Add(Group(Ui.T("language"), uiLanguage, Text(Ui.T("languageNote")), apply));
        if(Ui.Language != "tr") stack.Add(Text(Ui.T("scope")));
        var personal = new Entry { Placeholder = Ui.T("profileLegacyNote"), Text = Preferences.Default.Get("avoid", "") };
        var feedback = Text("");
        stack.Add(Group(Ui.T("profilePersonalNote"), Text(Ui.T("profileLegacyNoteInfo")), personal,
            Action(Ui.T("savePreferences"), (_, _) => { Preferences.Default.Set("avoid", personal.Text ?? ""); feedback.Text = Ui.T("preferencesSaved"); }), feedback));
        stack.Add(Group(Ui.T("profileApplication"),
            Action(Ui.T("feedbackAction"), async (_, _) => await Navigation.PushModalAsync(new NavigationPage(new FeedbackPage()))),
            Action(Ui.T("privacy"), async (_, _) => await Navigation.PushModalAsync(new NavigationPage(new PrivacyPage()))),
            Action(Ui.T("profileConnectionCheck"), async (_, _) => await Navigation.PushModalAsync(new NavigationPage(new ConnectionCheckPage()))),
            Text(Ui.F("profileVersion", AppInfo.Current.VersionString, AppInfo.Current.BuildString)), Text(Ui.T("testSetup"))));
        return Page(Ui.T("profile"), stack);
    }
}
