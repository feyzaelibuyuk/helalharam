namespace helalharam
{
    public partial class App : Application
    {
        public App()
        {
            InitializeComponent();
        }

        protected override Window CreateWindow(IActivationState? activationState)
        {
            var window = new Window();
            if (Preferences.Default.Get(OnboardingDisclaimerPage.AcceptedKey, false))
            {
                window.Page = new HomePage();
            }
            else
            {
                window.Page = new OnboardingDisclaimerPage(() => window.Page = new HomePage());
            }
            return window;
        }
    }
}
