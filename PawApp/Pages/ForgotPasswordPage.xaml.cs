using PawApp.Shared.Helpers;
using PawApp.Shared.Interfaces;

namespace PawApp.Pages;

public partial class ForgotPasswordPage : ContentPage
{
    private readonly IAuthService _authService;

    public ForgotPasswordPage(IAuthService authService)
    {
        InitializeComponent();
        _authService = authService;
    }

    private async void OnSendResetClicked(object? sender, EventArgs e)
    {
        var email = EmailEntry.Text?.Trim() ?? string.Empty;

        if (!Validators.CheckRequired(email) || !Validators.IsValidEmail(email))
        {
            await DisplayAlertAsync("Invalid Email", "Please enter a valid email address.", "OK");
            return;
        }

        SendButton.IsEnabled = false;
        SendButton.Text = "Sending...";

        var success = await _authService.SendPasswordResetEmailAsync(email);

        SendButton.IsEnabled = true;
        SendButton.Text = "Send Reset Link";

        if (success)
        {
            // Show the green success banner and hide the email field
            SuccessBanner.IsVisible = true;
            EmailEntry.IsEnabled = false;
            SendButton.IsVisible = false;
        }
        else
        {
            await DisplayAlertAsync("Error", "Could not send reset email. Please make sure this email is registered.", "OK");
        }
    }

    private async void OnBackToLoginClicked(object? sender, EventArgs e)
    {
        await Shell.Current.GoToAsync("..");
    }
}
