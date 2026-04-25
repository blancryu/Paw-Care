namespace PawApp.Views;

public partial class OnboardingWelcomePopup : ContentView
{
    /// <summary>Raised when the user clicks "Show me around".</summary>
    public event EventHandler? StartWalkthroughRequested;

    /// <summary>Raised when the user clicks "Skip for now".</summary>
    public event EventHandler? SkipRequested;

    public OnboardingWelcomePopup()
    {
        InitializeComponent();
    }

    private void OnShowMeAroundClicked(object? sender, EventArgs e)
    {
        StartWalkthroughRequested?.Invoke(this, EventArgs.Empty);
    }

    private void OnSkipTapped(object? sender, TappedEventArgs e)
    {
        SkipRequested?.Invoke(this, EventArgs.Empty);
    }
}
