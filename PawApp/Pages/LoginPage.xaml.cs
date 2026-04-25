using PawApp.Shared.Helpers;
using PawApp.Shared.Interfaces;

namespace PawApp.Pages;

public partial class LoginPage : ContentPage
{
    private readonly IAuthService _authService;

    public LoginPage(IAuthService authService)
    {
        InitializeComponent();
        _authService = authService;
    }

    private async void OnLoginClicked(object? sender, EventArgs e)
    {
        var email = EmailEntry.Text ?? string.Empty;
        var password = PasswordEntry.Text ?? string.Empty;

        if (!Validators.CheckRequired(email) || !Validators.IsValidEmail(email))
        {
            await DisplayAlertAsync("Error", "Please enter a valid email.", "OK");
            return;
        }

        if (!Validators.CheckRequired(password))
        {
            await DisplayAlertAsync("Error", "Password is required.", "OK");
            return;
        }

        var success = await _authService.LoginAsync(email, password);

        if (!success)
        {
            await DisplayAlertAsync("Error", "Invalid email or password.", "OK");
            return;
        }

        var user = await _authService.GetCurrentUserAsync();
        if (user != null && user.Role == "Admin")
        {
            await Shell.Current.GoToAsync("//AdminDashboardPage");
        }
        else
        {
            await Shell.Current.GoToAsync("//DashboardPage");
        }
    }

    private async void OnGoToRegisterClicked(object? sender, EventArgs e)
    {
        await Shell.Current.GoToAsync(nameof(RegisterPage));
    }

    private async void OnForgotPasswordClicked(object? sender, EventArgs e)
    {
        await Shell.Current.GoToAsync(nameof(ForgotPasswordPage));
    }
}
