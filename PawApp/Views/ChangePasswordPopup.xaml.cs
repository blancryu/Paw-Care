namespace PawApp.Views;

public partial class ChangePasswordPopup : ContentView
{
    // Raised when the popup should be dismissed (cancel or success)
    public event EventHandler? Closed;

    // True only when password was actually changed successfully (not just closed/cancelled)
    public bool WasSuccessful { get; private set; }

    // Set by ProfilePage — receives (currentPassword, newPassword) → returns success bool
    public Func<string, string, Task<bool>>? PasswordChangeRequested { get; set; }

    public ChangePasswordPopup()
    {
        InitializeComponent();
    }

    private void OnCloseTapped(object? sender, EventArgs e)
    {
        Closed?.Invoke(this, EventArgs.Empty);
    }

    private async void OnUpdateClicked(object? sender, EventArgs e)
    {
        var current = CurrentPasswordEntry.Text?.Trim() ?? "";
        var newPass = NewPasswordEntry.Text?.Trim() ?? "";
        var confirm = ConfirmPasswordEntry.Text?.Trim() ?? "";

        // Clear previous error
        HideError();

        // Validation
        if (string.IsNullOrEmpty(current) || string.IsNullOrEmpty(newPass) || string.IsNullOrEmpty(confirm))
        {
            ShowError("All fields are required.");
            return;
        }

        if (newPass.Length < 6)
        {
            ShowError("New password must be at least 6 characters.");
            return;
        }

        if (newPass != confirm)
        {
            ShowError("New password and confirm password do not match.");
            return;
        }

        SetLoading(true);

        bool success = false;
        if (PasswordChangeRequested != null)
            success = await PasswordChangeRequested(current, newPass);

        SetLoading(false);

        if (success)
        {
            WasSuccessful = true;
            Closed?.Invoke(this, EventArgs.Empty);
        }
        else
        {
            ShowError("Failed to update. Check your current password and try again.");
        }
    }

    private void ShowError(string message)
    {
        ErrorLabel.Text      = message;
        ErrorLabel.IsVisible = true;
    }

    private void HideError()
    {
        ErrorLabel.IsVisible = false;
        ErrorLabel.Text      = "";
    }

    private void SetLoading(bool loading)
    {
        Loader.IsVisible      = loading;
        Loader.IsRunning      = loading;
        UpdateButton.IsEnabled = !loading;
    }
}
