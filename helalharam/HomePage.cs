using HelalRehber.Shared;
using Microsoft.Maui.Controls.Shapes;

namespace helalharam;

public sealed class HomePage : TabbedPage
{
    private readonly Color brandGreen = Color.FromArgb("#0EA84B");
    private readonly Color darkText = Color.FromArgb("#18241F");
    private readonly Color mutedText = Color.FromArgb("#6B7B74");

    public HomePage()
    {
        Title = "Helal Rehber";
        FlowDirection = Ui.Direction;
        BarBackgroundColor = Colors.White;
        BarTextColor = darkText;
        SelectedTabColor = brandGreen;
        UnselectedTabColor = Color.FromArgb("#7B8C84");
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

    private static Shadow CardShadow() => new() { Brush = Color.FromArgb("#0D291C"), Offset = new Point(0, 4), Radius = 12, Opacity = 0.08f };

    private View Header(string title, string subtitle, string icon = "✨")
    {
        var grid = new Grid { ColumnDefinitions = [new ColumnDefinition(new GridLength(46)), new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto)], ColumnSpacing = 12 };
        grid.Add(new Border
        {
            WidthRequest = 46,
            HeightRequest = 46,
            StrokeThickness = 0,
            BackgroundColor = Color.FromArgb("#29FFFFFF"),
            StrokeShape = new RoundRectangle { CornerRadius = 15 },
            VerticalOptions = LayoutOptions.Center,
            Content = new Label { Text = icon, FontSize = 22, HorizontalTextAlignment = TextAlignment.Center, VerticalTextAlignment = TextAlignment.Center }
        }, 0, 0);

        var left = new VerticalStackLayout { Spacing = 2, VerticalOptions = LayoutOptions.Center };
        left.Add(new Label { Text = title, FontSize = 22, FontAttributes = FontAttributes.Bold, TextColor = Colors.White });
        left.Add(new Label { Text = subtitle, FontSize = 12, TextColor = Color.FromArgb("#D1FAE5"), MaxLines = 2, LineBreakMode = LineBreakMode.TailTruncation });
        grid.Add(left, 1, 0);

        var pills = new HorizontalStackLayout { Spacing = 8, VerticalOptions = LayoutOptions.Center };
        var bell = new Button
        {
            Text = "🔔",
            FontSize = 15,
            WidthRequest = 38,
            HeightRequest = 38,
            CornerRadius = 19,
            Padding = 0,
            BackgroundColor = Color.FromArgb("#29FFFFFF"),
            TextColor = Colors.White
        };
        bell.Clicked += async (_, _) => await Navigation.PushModalAsync(new NavigationPage(new CommunityPage(true)));
        pills.Add(bell);
        pills.Add(new Border
        {
            WidthRequest = 38,
            HeightRequest = 38,
            StrokeThickness = 1,
            Stroke = Color.FromArgb("#45FFFFFF"),
            BackgroundColor = Color.FromArgb("#26FFFFFF"),
            StrokeShape = new RoundRectangle { CornerRadius = 19 },
            Content = new Label
            {
                Text = Ui.Language.ToUpperInvariant(),
                FontSize = 12,
                FontAttributes = FontAttributes.Bold,
                TextColor = Colors.White,
                HorizontalTextAlignment = TextAlignment.Center,
                VerticalTextAlignment = TextAlignment.Center
            }
        });
        grid.Add(pills, 2, 0);

        return new Border
        {
            Padding = new Thickness(18, 18),
            StrokeThickness = 0,
            StrokeShape = new RoundRectangle { CornerRadius = 24 },
            Shadow = new Shadow { Brush = Color.FromArgb("#093B22"), Offset = new Point(0, 6), Radius = 16, Opacity = 0.2f },
            Background = new LinearGradientBrush(
                [new GradientStop(Color.FromArgb("#084D2B"), 0f), new GradientStop(Color.FromArgb("#0D7A42"), 0.55f), new GradientStop(Color.FromArgb("#0EA84B"), 1f)],
                new Point(0, 0), new Point(1, 1)),
            Content = grid
        };
    }

    private Border ActionTile(string icon, string title, string subtitle, string iconBg, EventHandler<TappedEventArgs> handler)
    {
        var stack = new VerticalStackLayout { Spacing = 8 };
        stack.Add(new Border
        {
            WidthRequest = 44,
            HeightRequest = 44,
            StrokeThickness = 0,
            BackgroundColor = Color.FromArgb(iconBg),
            StrokeShape = new RoundRectangle { CornerRadius = 14 },
            HorizontalOptions = LayoutOptions.Start,
            Content = new Label { Text = icon, FontSize = 20, HorizontalTextAlignment = TextAlignment.Center, VerticalTextAlignment = TextAlignment.Center }
        });
        stack.Add(new Label { Text = title, FontSize = 14, FontAttributes = FontAttributes.Bold, TextColor = darkText, MaxLines = 2, LineBreakMode = LineBreakMode.TailTruncation });
        stack.Add(new Label { Text = subtitle, FontSize = 12, TextColor = mutedText, MaxLines = 2, LineBreakMode = LineBreakMode.TailTruncation });

        var card = new Border
        {
            Padding = 16,
            BackgroundColor = Colors.White,
            StrokeThickness = 0,
            StrokeShape = new RoundRectangle { CornerRadius = 20 },
            Shadow = CardShadow(),
            Content = stack
        };
        var tap = new TapGestureRecognizer();
        tap.Tapped += handler;
        card.GestureRecognizers.Add(tap);
        return card;
    }

    private Border Group(string title, params View[] views)
    {
        var content = new VerticalStackLayout { Spacing = 12 };
        content.Add(new Label { Text = title.ToUpperInvariant(), FontSize = 11, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#0A7A3A") });
        foreach (var view in views) content.Add(view);
        return new Border
        {
            Content = content,
            Padding = 18,
            BackgroundColor = Colors.White,
            StrokeThickness = 0,
            StrokeShape = new RoundRectangle { CornerRadius = 20 },
            Shadow = CardShadow()
        };
    }

    private ContentPage Page(string title, VerticalStackLayout stack)
    {
        stack.MaximumWidthRequest = 760;
        stack.HorizontalOptions = LayoutOptions.Center;
        return new()
        {
            Title = title,
            BackgroundColor = Color.FromArgb("#F2F6F3"),
            FlowDirection = Ui.Direction,
            Content = new ScrollView { Content = stack }
        };
    }

    private static Label Text(string value, int size = 14, string hex = "#3D4F47") =>
        new() { Text = value, FontSize = size, TextColor = Color.FromArgb(hex) };

    private Button PrimaryAction(string title, EventHandler handler)
    {
        var button = new Button
        {
            Text = title,
            BackgroundColor = brandGreen,
            TextColor = Colors.White,
            FontAttributes = FontAttributes.Bold,
            FontSize = 14,
            CornerRadius = 12,
            Padding = new Thickness(14, 11)
        };
        button.Clicked += handler;
        return button;
    }

    private Button SecondaryAction(string title, EventHandler handler, string bg = "#F2F6F4", string fg = "#18241F")
    {
        var button = new Button
        {
            Text = title,
            BackgroundColor = Color.FromArgb(bg),
            TextColor = Color.FromArgb(fg),
            FontAttributes = FontAttributes.Bold,
            FontSize = 13,
            CornerRadius = 12,
            Padding = new Thickness(14, 10)
        };
        button.Clicked += handler;
        return button;
    }

    private ContentPage Menu()
    {
        var stack = new VerticalStackLayout { Padding = new Thickness(18, 16, 18, 28), Spacing = 16 };
        stack.Add(Header(Ui.T("menuHeading"), Ui.T("menuIntro"), "🍽️"));

        // Amber Open Food / Restaurant Mode Banner
        var bannerGrid = new Grid { ColumnDefinitions = [new ColumnDefinition(new GridLength(36)), new ColumnDefinition(GridLength.Star)], ColumnSpacing = 10 };
        bannerGrid.Add(new Label { Text = "🍴", FontSize = 22, VerticalTextAlignment = TextAlignment.Start }, 0, 0);
        var bannerText = new VerticalStackLayout { Spacing = 3 };
        bannerText.Add(new Label { Text = Ui.T("menuOpenFoodModeTitle"), FontSize = 14, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#9A5B0E") });
        bannerText.Add(new Label { Text = Ui.T("menuOpenFoodModeBody"), FontSize = 12, TextColor = Color.FromArgb("#7A520C") });
        bannerGrid.Add(bannerText, 1, 0);
        stack.Add(new Border
        {
            Padding = 14,
            BackgroundColor = Color.FromArgb("#FEF6E4"),
            Stroke = Color.FromArgb("#EFE0B2"),
            StrokeThickness = 1,
            StrokeShape = new RoundRectangle { CornerRadius = 18 },
            Content = bannerGrid
        });

        // 2-Column Visual Action Tiles (replaces plain stacked buttons!)
        var menuTiles = new Grid
        {
            ColumnDefinitions = [new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Star)],
            RowDefinitions = [new RowDefinition(GridLength.Auto), new RowDefinition(GridLength.Auto)],
            ColumnSpacing = 12,
            RowSpacing = 12
        };
        menuTiles.Add(ActionTile("📷", Ui.T("menuReadPhoto"), "Menü veya yemek fotoğrafını OCR ile oku", "#E8F7EE",
            async (_, _) => await Navigation.PushModalAsync(new NavigationPage(new OcrPage(1)))), 0, 0);
        menuTiles.Add(ActionTile("🔊", Ui.T("menuQuestionCards"), "10 dilde sesli restoran soru kartları", "#EAF2FD",
            async (_, _) => await Navigation.PushModalAsync(new NavigationPage(new QuestionCardsPage()))), 1, 0);
        var nearbyTile = ActionTile("🗺️", Ui.T("menuNearby"), "OpenStreetMap ile yakındaki helal mekanlar", "#FEF6E4",
            async (_, _) => await Navigation.PushModalAsync(new NavigationPage(new TravelPage())));
        Grid.SetColumnSpan(nearbyTile, 2);
        menuTiles.Add(nearbyTile, 0, 1);
        stack.Add(menuTiles);

        // Manual Menu Input + Allergen Check + Questions
        var sourceLanguages = new[]
        {
            (Name: "Türkçe", Code: "tr"),
            (Name: "English", Code: "en"),
            (Name: "Français", Code: "fr"),
            (Name: "Deutsch", Code: "de"),
            (Name: Ui.T("menuSourceOther"), Code: "other")
        };
        var defaultSource = Ui.Language switch { "tr" => "tr", "en" => "en", _ => "other" };
        var sourceLanguage = new Picker
        {
            Title = Ui.T("menuSourceLanguage"),
            ItemsSource = sourceLanguages.Select(x => x.Name).ToArray(),
            SelectedIndex = Array.FindIndex(sourceLanguages, x => x.Code == defaultSource),
            TextColor = darkText
        };
        var input = new Editor
        {
            Placeholder = Ui.T("menuExample"),
            HeightRequest = 120,
            TextColor = darkText,
            BackgroundColor = Color.FromArgb("#F7F9F8")
        };
        var menuAllergens = new VerticalStackLayout { Spacing = 10 };
        var output = Text("", 14, "#18241F");

        stack.Add(Group("İŞLETMEYE NE SORAYIM?",
            sourceLanguage,
            new Border
            {
                Padding = 8,
                BackgroundColor = Color.FromArgb("#F7F9F8"),
                Stroke = Color.FromArgb("#DFE7E2"),
                StrokeShape = new RoundRectangle { CornerRadius = 12 },
                Content = input
            },
            PrimaryAction(Ui.T("menuPrepareQuestions"), async (_, _) =>
            {
                var value = input.Text?.Trim() ?? "";
                menuAllergens.Clear();
                if (value.Length == 0) { output.Text = Ui.T("menuEnterText"); return; }
                var selectedSource = sourceLanguage.SelectedIndex >= 0 ? sourceLanguages[sourceLanguage.SelectedIndex].Code : "other";
                OcrPage.AppendMenuAnalysisCards(menuAllergens, MenuAnalyzer.Analyze(value));
                await DeviceFoodPreferences.AppendAsync(this, menuAllergens, value, selectedSource);
                var suggestions = MenuQuestions.Prepare(value, selectedSource);
                output.Text = Ui.T("menuQuestionsTurkishNote") + "\n\n" + suggestions;
            })));

        stack.Add(menuAllergens);
        stack.Add(output);
        return Page(Ui.T("menu"), stack);
    }

    private ContentPage Community()
    {
        var stack = new VerticalStackLayout { Padding = new Thickness(18, 16, 18, 28), Spacing = 16 };
        stack.Add(Header(Ui.T("community"), Ui.T("communityIntro"), "👥"));

        var communityTiles = new Grid { ColumnDefinitions = [new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Star)], ColumnSpacing = 12 };
        communityTiles.Add(ActionTile("💬", Ui.T("communityPostsButton"), "Paylaşımlar, % faydalı oy oranları ve rozetler", "#E8F7EE",
            async (_, _) => await Navigation.PushModalAsync(new NavigationPage(new CommunityPage()))), 0, 0);
        communityTiles.Add(ActionTile("🔔", Ui.T("notifications"), "İnceleme ve durum bildirimlerin", "#EAF2FD",
            async (_, _) => await Navigation.PushModalAsync(new NavigationPage(new CommunityPage(true)))), 1, 0);
        stack.Add(communityTiles);

        var local = new VerticalStackLayout { Spacing = 10, IsVisible = false };
        var toggleDraft = SecondaryAction("✎ " + Ui.T("communityLocalDraftButton"), (_, _) => local.IsVisible = !local.IsVisible);
        local.Add(Text(Ui.T("communityLocalOnlyNote"), 12, "#6B7B74"));
        var shop = new Entry { Placeholder = Ui.T("communityShop") };
        var dish = new Entry { Placeholder = Ui.T("communityDish") };
        var date = new DatePicker { Date = DateTime.Today, MaximumDate = DateTime.Today };
        var question = new Entry { Placeholder = Ui.T("communityQuestion") };
        var answer = new Editor { Placeholder = Ui.T("communityAnswer"), HeightRequest = 90 };
        var source = new Entry { Placeholder = Ui.T("communitySource") };
        var saved = Text(Preferences.Default.Get("communityDraft", Ui.T("communityNoDraft")), 13, "#3D4F47");
        foreach (var view in new View[] { shop, dish, date, question, answer, source }) local.Add(view);
        local.Add(PrimaryAction(Ui.T("communitySaveLocal"), (_, _) =>
        {
            if (new[] { shop.Text, dish.Text, question.Text, answer.Text }.Any(string.IsNullOrWhiteSpace))
            { saved.Text = Ui.T("communityRequired"); return; }
            saved.Text = Ui.F("communitySavedFormat", shop.Text ?? "", dish.Text ?? "", date.Date, question.Text ?? "", answer.Text ?? "", source.Text ?? "");
            Preferences.Default.Set("communityDraft", saved.Text);
        }));
        local.Add(SecondaryAction(Ui.T("communityDeleteLocal"), (_, _) =>
        {
            Preferences.Default.Remove("communityDraft");
            saved.Text = Ui.T("communityDeleted");
        }, "#FDECEC", "#B91C1C"));
        local.Add(saved);

        stack.Add(Group(Ui.T("communityLocalDraftButton"), toggleDraft, local));
        return Page(Ui.T("community"), stack);
    }

    private ContentPage Profile()
    {
        var stack = new VerticalStackLayout { Padding = new Thickness(18, 16, 18, 28), Spacing = 16 };
        stack.Add(Header(Ui.T("profileHeading"), Ui.T("profileSubtitle"), "🛡️"));

        // Card 1: BESLENME TERCİHLERİM (matches Profil ve Tercihler mockup!)
        var allergenValue = new Label { Text = Ui.T("profileNoneSelected"), FontSize = 13, FontAttributes = FontAttributes.Bold, TextColor = darkText, HorizontalTextAlignment = TextAlignment.End };
        var customValue = new Label { Text = Ui.T("profileNoneSelected"), FontSize = 13, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#B5720C"), HorizontalTextAlignment = TextAlignment.End };

        View SummaryRow(string label, Label valueLabel)
        {
            var g = new Grid { ColumnDefinitions = [new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star)], ColumnSpacing = 10, Padding = new Thickness(0, 4) };
            g.Add(new Label { Text = label, FontSize = 13, TextColor = mutedText, VerticalTextAlignment = TextAlignment.Center }, 0, 0);
            g.Add(valueLabel, 1, 0);
            return g;
        }

        var halalValue = new Label { Text = Ui.T("profileHalalStandard"), FontSize = 13, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#0F8A43"), HorizontalTextAlignment = TextAlignment.End };
        stack.Add(Group(Ui.T("profileDietGroup"),
            SummaryRow(Ui.T("profileHalalSensitivity"), halalValue),
            SummaryRow(Ui.T("profileAllergenRow"), allergenValue),
            SummaryRow(Ui.T("profileCustomAvoidRow"), customValue),
            Text(Ui.T("profileLimit"), 12, "#6B7B74"),
            PrimaryAction("⚙ " + Ui.T("profileAllergenSettings"), async (_, _) => await Navigation.PushModalAsync(new NavigationPage(new FoodPreferencesPage())))));

        // Card 2: DİL VE ÇEVİRİ AYARLARI (3 horizontal tiles like mockup!)
        var langTiles = new Grid { ColumnDefinitions = [new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Star)], ColumnSpacing = 8 };
        Border LangTile(string caption, string value) => new()
        {
            Padding = new Thickness(8, 10),
            BackgroundColor = Color.FromArgb("#F5F7F6"),
            Stroke = Color.FromArgb("#E5ECE8"),
            StrokeThickness = 1,
            StrokeShape = new RoundRectangle { CornerRadius = 12 },
            Content = new VerticalStackLayout
            {
                Spacing = 3,
                Children =
                {
                    new Label { Text = caption, FontSize = 10, TextColor = mutedText, HorizontalTextAlignment = TextAlignment.Center },
                    new Label { Text = value, FontSize = 12, FontAttributes = FontAttributes.Bold, TextColor = darkText, HorizontalTextAlignment = TextAlignment.Center }
                }
            }
        };
        var currentLangName = Ui.Language switch { "en" => "English (EN)", "ar" => "العربية (AR)", _ => "Türkçe (TR)" };
        langTiles.Add(LangTile(Ui.T("language"), currentLangName), 0, 0);
        langTiles.Add(LangTile("Kaynak Dil", "Otomatik"), 1, 0);
        langTiles.Add(LangTile("Çeviri Dili", "Türkçe"), 2, 0);

        var uiLanguage = new Picker
        {
            Title = Ui.T("language"),
            ItemsSource = new[] { "Türkçe", "English", "العربية" },
            SelectedIndex = Array.IndexOf(UiCatalog.Languages, Ui.Language),
            TextColor = darkText
        };
        var apply = PrimaryAction(Ui.T("applyLanguage"), async (_, _) =>
        {
            if (uiLanguage.SelectedIndex < 0) return;
            if (!await DisplayAlertAsync(Ui.T("confirmLanguage"), Ui.T("languageNote"), Ui.T("apply"), Ui.T("cancel"))) return;
            Preferences.Default.Set("ui-language", UiCatalog.Languages[uiLanguage.SelectedIndex]);
            if (Window is { } window) { var home = new HomePage(); home.CurrentPage = home.Children.Last(); window.Page = home; }
        });
        stack.Add(Group(Ui.T("profileLangSettingsCard"), langTiles, uiLanguage, Text(Ui.T("languageNote"), 12, "#6B7B74"), apply));
        if (Ui.Language != "tr") stack.Add(Text(Ui.T("scope"), 12, "#6B7B74"));

        // Card 3: KEŞİF VE ARAÇLAR (2-Column Visual Tiles!)
        var exploreTiles = new Grid
        {
            ColumnDefinitions = [new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Star)],
            RowDefinitions = [new RowDefinition(GridLength.Auto), new RowDefinition(GridLength.Auto)],
            ColumnSpacing = 12,
            RowSpacing = 12
        };
        exploreTiles.Add(ActionTile("🔬", Ui.T("ecodesNav"), "24 katkı maddesi rehberi", "#E8F7EE",
            async (_, _) => await Navigation.PushModalAsync(new NavigationPage(new ECodeGlossaryPage()))), 0, 0);
        exploreTiles.Add(ActionTile("🌐", Ui.T("profileTranslation"), "Etiket ve menü çevirisi", "#EAF2FD",
            async (_, _) => await Navigation.PushModalAsync(new NavigationPage(new TranslationPage()))), 1, 0);
        exploreTiles.Add(ActionTile("🗺️", Ui.T("profileTravel"), "Yakındaki helal mekanlar", "#E8F7EE",
            async (_, _) => await Navigation.PushModalAsync(new NavigationPage(new TravelPage()))), 0, 1);
        exploreTiles.Add(ActionTile("📜", Ui.T("profileCertificates"), "Resmî sertifika kaynakları", "#FEF6E4",
            async (_, _) => await Navigation.PushModalAsync(new NavigationPage(new CertificateEvidencePage()))), 1, 1);
        stack.Add(exploreTiles);

        // Card 4: Version + Connection Check Bar (matches mockup bottom card!)
        var versionBar = new Grid { ColumnDefinitions = [new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto)], ColumnSpacing = 8 };
        versionBar.Add(new Label
        {
            Text = Ui.F("profileVersion", AppInfo.Current.VersionString, AppInfo.Current.BuildString),
            FontSize = 13,
            FontAttributes = FontAttributes.Bold,
            TextColor = darkText,
            VerticalTextAlignment = TextAlignment.Center
        }, 0, 0);
        var checkBtn = new Button
        {
            Text = Ui.T("profileConnectionCheck"),
            BackgroundColor = Color.FromArgb("#E8F7EE"),
            TextColor = Color.FromArgb("#0F8A43"),
            FontSize = 12,
            FontAttributes = FontAttributes.Bold,
            CornerRadius = 10,
            Padding = new Thickness(12, 6)
        };
        checkBtn.Clicked += async (_, _) => await Navigation.PushModalAsync(new NavigationPage(new ConnectionCheckPage()));
        versionBar.Add(checkBtn, 1, 0);

        stack.Add(Group(Ui.T("profileApplication"),
            versionBar,
            SecondaryAction("ℹ " + Ui.T("onboardingReplayButton"), async (_, _) =>
                await Navigation.PushModalAsync(new OnboardingDisclaimerPage(async () => await Navigation.PopModalAsync()))),
            SecondaryAction("💬 " + Ui.T("feedbackAction"), async (_, _) => await Navigation.PushModalAsync(new NavigationPage(new FeedbackPage()))),
            SecondaryAction("🔒 " + Ui.T("privacy"), async (_, _) => await Navigation.PushModalAsync(new NavigationPage(new PrivacyPage()))),
            Text(Ui.T("testSetup"), 11, "#7D8E86")));

        var profilePage = Page(Ui.T("profile"), stack);
        profilePage.Appearing += async (_, _) =>
        {
            try
            {
                var prefs = FoodPreferenceRules.Read(await SecureStorage.Default.GetAsync(DeviceFoodPreferences.Key));
                var parts = new List<string>();
                if (prefs.Allergens.Length > 0) parts.Add($"{prefs.Allergens.Length} alerjen");
                if (prefs.AvoidLactose) parts.Add("Laktoz");
                if (prefs.AvoidGluten) parts.Add("Glüten");
                if (!string.IsNullOrWhiteSpace(prefs.Diet) && prefs.Diet != "none") parts.Add(prefs.Diet);
                allergenValue.Text = parts.Count == 0 ? Ui.T("profileNoneSelected") : string.Join(", ", parts);
                customValue.Text = string.IsNullOrWhiteSpace(prefs.Custom) ? Ui.T("profileNoneSelected") : prefs.Custom;
            }
            catch (Exception)
            {
                allergenValue.Text = Ui.T("profileNoneSelected");
                customValue.Text = Ui.T("profileNoneSelected");
            }
        };
        return profilePage;
    }
}
