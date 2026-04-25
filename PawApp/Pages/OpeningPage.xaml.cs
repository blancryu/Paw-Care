namespace PawApp.Pages;

public partial class OpeningPage : ContentPage
{
    public OpeningPage()
    {
        InitializeComponent();
    }

    private async void OnGetStartedClicked(object? sender, EventArgs e)
    {
        await Shell.Current.GoToAsync("//LoginPage");
    }
}
