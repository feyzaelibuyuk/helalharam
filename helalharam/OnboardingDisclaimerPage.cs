using Microsoft.Maui.Controls.Shapes;

namespace helalharam;

public sealed class OnboardingDisclaimerPage : ContentPage
{
    public const string AcceptedKey = "onboarding-accepted-v1";
    private readonly Action onAccepted;

    public OnboardingDisclaimerPage(Action onAcceptedAction)
    {
        onAccepted = onAcceptedAction;
        Title = "Helal Rehber";
        BackgroundColor = Color.FromArgb("#F7F9F8");
        FlowDirection = Ui.Direction;

        var stack = new VerticalStackLayout { Padding = new Thickness(22, 32, 22, 32), Spacing = 16 };

        // Brand Logo Card
        stack.Add(new Border
        {
            WidthRequest = 92,
            HeightRequest = 92,
            StrokeThickness = 0,
            BackgroundColor = Colors.Transparent,
            HorizontalOptions = LayoutOptions.Center,
            StrokeShape = new RoundRectangle { CornerRadius = 24 },
            Content = new Image { Source = "app_logo.png", WidthRequest = 92, HeightRequest = 92, Aspect = Aspect.AspectFill }
        });

        stack.Add(new Label
        {
            Text = Ui.T("onboardingTitle"),
            FontSize = 26,
            FontAttributes = FontAttributes.Bold,
            TextColor = Color.FromArgb("#18241F"),
            HorizontalTextAlignment = TextAlignment.Center
        });
        stack.Add(new Label
        {
            Text = Ui.T("onboardingSubtitle"),
            FontSize = 14,
            TextColor = Color.FromArgb("#5E7168"),
            HorizontalTextAlignment = TextAlignment.Center
        });

        stack.Add(InfoTile("✓", "#E8F7EE", "#0F8A43", Ui.T("onboardingCard1Title"), Ui.T("onboardingCard1Body")));
        stack.Add(InfoTile("!", "#FDF6DF", "#B5720C", Ui.T("onboardingCard2Title"), Ui.T("onboardingCard2Body")));
        stack.Add(InfoTile("ⓘ", "#EAF2FD", "#1D5ED6", Ui.T("onboardingCard3Title"), Ui.T("onboardingCard3Body")));

        var acceptCheck = new CheckBox { Color = Color.FromArgb("#0EA84B"), VerticalOptions = LayoutOptions.Center };
        var acceptRow = new Grid
        {
            ColumnDefinitions = [new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star)],
            ColumnSpacing = 10
        };
        acceptRow.Add(acceptCheck, 0, 0);
        acceptRow.Add(new Label
        {
            Text = Ui.T("onboardingConsent"),
            FontSize = 13,
            TextColor = Color.FromArgb("#18241F"),
            VerticalTextAlignment = TextAlignment.Center
        }, 1, 0);

        stack.Add(new Border
        {
            Padding = new Thickness(12, 10),
            BackgroundColor = Colors.White,
            Stroke = Color.FromArgb("#DFE7E2"),
            StrokeThickness = 1,
            StrokeShape = new RoundRectangle { CornerRadius = 14 },
            Content = acceptRow
        });

        var hintLabel = new Label
        {
            Text = Ui.T("onboardingConsentRequired"),
            FontSize = 12,
            TextColor = Color.FromArgb("#B91C1C"),
            IsVisible = false,
            HorizontalTextAlignment = TextAlignment.Center
        };
        stack.Add(hintLabel);

        var startButton = new Button
        {
            Text = Ui.T("onboardingStartButton"),
            BackgroundColor = Color.FromArgb("#9CDAB4"),
            TextColor = Colors.White,
            FontSize = 16,
            FontAttributes = FontAttributes.Bold,
            CornerRadius = 14,
            Padding = new Thickness(16, 14)
        };
        acceptCheck.CheckedChanged += (_, e) =>
        {
            startButton.BackgroundColor = Color.FromArgb(e.Value ? "#0EA84B" : "#9CDAB4");
            if (e.Value) hintLabel.IsVisible = false;
        };
        startButton.Clicked += (_, _) =>
        {
            if (!acceptCheck.IsChecked)
            {
                hintLabel.IsVisible = true;
                return;
            }
            Preferences.Default.Set(AcceptedKey, true);
            onAccepted();
        };
        stack.Add(startButton);

        Content = new ScrollView { Content = stack };
    }

    private static Border InfoTile(string icon, string iconBg, string iconFg, string title, string body)
    {
        var grid = new Grid { ColumnDefinitions = [new ColumnDefinition(new GridLength(40)), new ColumnDefinition(GridLength.Star)], ColumnSpacing = 12 };
        grid.Add(new Border
        {
            WidthRequest = 40,
            HeightRequest = 40,
            StrokeThickness = 0,
            BackgroundColor = Color.FromArgb(iconBg),
            StrokeShape = new RoundRectangle { CornerRadius = 12 },
            VerticalOptions = LayoutOptions.Start,
            Content = new Label
            {
                Text = icon,
                FontSize = 18,
                FontAttributes = FontAttributes.Bold,
                TextColor = Color.FromArgb(iconFg),
                HorizontalTextAlignment = TextAlignment.Center,
                VerticalTextAlignment = TextAlignment.Center
            }
        }, 0, 0);

        var text = new VerticalStackLayout { Spacing = 3 };
        text.Add(new Label { Text = title, FontSize = 14, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#18241F") });
        text.Add(new Label { Text = body, FontSize = 12, TextColor = Color.FromArgb("#5E7168") });
        grid.Add(text, 1, 0);

        return new Border
        {
            Padding = 14,
            BackgroundColor = Colors.White,
            Stroke = Color.FromArgb("#E5ECE8"),
            StrokeThickness = 1,
            StrokeShape = new RoundRectangle { CornerRadius = 16 },
            Content = grid
        };
    }
}
