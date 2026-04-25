namespace PawApp.Pages;

public partial class AboutAppPage : ContentPage
{
    private bool _isOverviewTab = true;

    public AboutAppPage()
    {
        InitializeComponent();
    }

    private async void OnBackTapped(object? sender, TappedEventArgs e)
    {
        await Shell.Current.GoToAsync("..");
    }

    private void OnOverviewTabTapped(object? sender, TappedEventArgs e)
        => SwitchTab(showOverview: true);

    private void OnDetailsTabTapped(object? sender, TappedEventArgs e)
        => SwitchTab(showOverview: false);

    private void SwitchTab(bool showOverview)
    {
        _isOverviewTab = showOverview;

        OverviewPanel.IsVisible = showOverview;
        DetailsPanel.IsVisible  = !showOverview;

        OverviewTabLabel.TextColor      = showOverview ? Color.FromArgb("#FF8A00") : Color.FromArgb("#9CA3AF");
        OverviewTabLabel.FontAttributes = showOverview ? FontAttributes.Bold : FontAttributes.None;
        OverviewTabBar.Color            = showOverview ? Color.FromArgb("#FF8A00") : Colors.Transparent;

        DetailsTabLabel.TextColor       = !showOverview ? Color.FromArgb("#FF8A00") : Color.FromArgb("#9CA3AF");
        DetailsTabLabel.FontAttributes  = !showOverview ? FontAttributes.Bold : FontAttributes.None;
        DetailsTabBar.Color             = !showOverview ? Color.FromArgb("#FF8A00") : Colors.Transparent;
    }
}
