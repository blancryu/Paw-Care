using PawApp.Shared.Interfaces;
using PawApp.Shared.Models;
using PawApp.Views;

namespace PawApp.Pages;

public partial class ProfilePage : ContentPage
{
    private readonly IAuthService _authService;
    private User? _currentUser;
    private ChangePasswordPopup? _passwordPopup;

    public ProfilePage(IAuthService authService)
    {
        InitializeComponent();
        _authService = authService;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await LoadUserProfileAsync();
    }

    // ── Data Loading ─────────────────────────────────────────────────────────

    private async Task LoadUserProfileAsync()
    {
        try
        {
            var user = await _authService.GetCurrentUserAsync();
            if (user?.Id == null) return;

            _currentUser = await _authService.GetFullProfileAsync(user.Id);

            if (_currentUser != null)
                UpdateViewModeUI();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error loading full profile: {ex.Message}");
        }
    }

    // ── UI Updates ───────────────────────────────────────────────────────────

    private void UpdateViewModeUI()
    {
        if (_currentUser == null) return;

        HeaderNameLabel.Text  = string.IsNullOrWhiteSpace(_currentUser.FullName) ? "Name Not Set" : _currentUser.FullName;
        HeaderEmailLabel.Text = _currentUser.Email ?? "";
        HeaderRoleLabel.Text  = _currentUser.Role ?? "User";
    }

    private void PopulateEditFields()
    {
        if (_currentUser == null) return;

        EditNameLabel.Text  = string.IsNullOrWhiteSpace(_currentUser.FullName) ? "Name Not Set" : _currentUser.FullName;
        EditEmailLabel.Text = _currentUser.Email ?? "";

        FullNameEntry.Text        = _currentUser.FullName;
        PhoneEntry.Text           = _currentUser.Phone;
        AddressEntry.Text         = _currentUser.Address;
        EmergencyNameEntry.Text   = _currentUser.EmergencyContactName;
        EmergencyNumberEntry.Text = _currentUser.EmergencyContactNumber;
    }

    // ── Panel Toggle ─────────────────────────────────────────────────────────

    private void ShowEditMode()
    {
        PopulateEditFields();
        ViewModePanel.IsVisible = false;
        EditModePanel.IsVisible = true;
    }

    private void ShowViewMode()
    {
        ViewModePanel.IsVisible = true;
        EditModePanel.IsVisible = false;
    }

    // ── Event Handlers (View Mode) ────────────────────────────────────────────

    private void OnEditClicked(object? sender, EventArgs e)
        => ShowEditMode();

    private async void OnLogoutTapped(object? sender, TappedEventArgs e)
    {
        bool answer = await DisplayAlertAsync("Sign Out", "Are you sure you want to sign out?", "Yes", "No");
        if (answer)
        {
            await _authService.LogoutAsync();
            await Shell.Current.GoToAsync("//LoginPage");
        }
    }

    // ── Event Handlers (Edit Mode) ────────────────────────────────────────────

    private void OnCancelTapped(object? sender, TappedEventArgs e)
        => ShowViewMode();

    private async void OnSaveClicked(object? sender, EventArgs e)
    {
        if (_currentUser == null) return;

        var name    = FullNameEntry.Text?.Trim() ?? "";
        var phone   = PhoneEntry.Text?.Trim() ?? "";
        var address = AddressEntry.Text?.Trim() ?? "";
        var eName   = EmergencyNameEntry.Text?.Trim() ?? "";
        var eNumber = EmergencyNumberEntry.Text?.Trim() ?? "";

        if (string.IsNullOrEmpty(name))
        {
            await DisplayAlertAsync("Validation", "Full Name is required.", "OK");
            return;
        }
        if (string.IsNullOrEmpty(phone) || phone.Length < 7)
        {
            await DisplayAlertAsync("Validation", "Please enter a valid Phone Number.", "OK");
            return;
        }
        if (string.IsNullOrEmpty(address))
        {
            await DisplayAlertAsync("Validation", "Address is required.", "OK");
            return;
        }
        if (string.IsNullOrEmpty(eName))
        {
            await DisplayAlertAsync("Validation", "Emergency Contact Name is required.", "OK");
            return;
        }
        if (string.IsNullOrEmpty(eNumber) || eNumber.Length < 7)
        {
            await DisplayAlertAsync("Validation", "Please enter a valid Emergency Contact Number.", "OK");
            return;
        }

        _currentUser.FullName               = name;
        _currentUser.Phone                  = phone;
        _currentUser.Address                = address;
        _currentUser.EmergencyContactName   = eName;
        _currentUser.EmergencyContactNumber = eNumber;

        SaveButton.IsEnabled = false;

        bool success = await _authService.UpdateUserProfileAsync(_currentUser);

        SaveButton.IsEnabled = true;

        if (success)
        {
            UpdateViewModeUI();
            ShowViewMode();
        }
        else
        {
            await DisplayAlertAsync("Error", "Failed to update profile. Please try again.", "OK");
        }
    }

    // ── About App ────────────────────────────────────────────────────────────

    private async void OnAboutAppTapped(object? sender, TappedEventArgs e)
    {
        await Shell.Current.GoToAsync(nameof(AboutAppPage));
    }

    // ── Change Password ──────────────────────────────────────────────────────

    private async void OnChangePasswordTapped(object? sender, TappedEventArgs e)
    {
        if (_passwordPopup != null) return;

        if (_currentUser?.Email == null)
        {
            await DisplayAlertAsync("Error", "User email not found.", "OK");
            return;
        }

        _passwordPopup = new ChangePasswordPopup();

        _passwordPopup.PasswordChangeRequested = async (currentPass, newPass) =>
            await _authService.ChangePasswordAsync(_currentUser.Email, currentPass, newPass);

        // Use TaskCompletionSource so we can properly await the Closed event
        var closedTcs = new TaskCompletionSource<bool>();
        _passwordPopup.Closed += (s, args) => closedTcs.TrySetResult(true);

        if (Content is Grid rootGrid)
        {
            _passwordPopup.HorizontalOptions = LayoutOptions.Fill;
            _passwordPopup.VerticalOptions   = LayoutOptions.Fill;
            rootGrid.Add(_passwordPopup);
            _passwordPopup.Opacity = 0;
            await _passwordPopup.FadeToAsync(1, 250);

            // Wait for user to close the popup (success or cancel)
            await closedTcs.Task;

            bool wasSuccessful = _passwordPopup.WasSuccessful;

            // Fade out and remove
            await _passwordPopup.FadeToAsync(0, 200);
            rootGrid.Remove(_passwordPopup);
            _passwordPopup = null;

            // Only show success message if password was actually changed
            if (wasSuccessful)
                await DisplayAlertAsync("Success", "Password changed successfully.", "OK");
        }
    }
}
