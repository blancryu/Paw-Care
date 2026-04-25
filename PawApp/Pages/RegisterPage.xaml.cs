using PawApp.Shared.Helpers;
using PawApp.Shared.Interfaces;
using PawApp.Shared.Models;
using PawApp.Services;

namespace PawApp.Pages;

public partial class RegisterPage : ContentPage
{
    private readonly IAuthService _authService;
    private readonly IEmailService _emailService;
    private readonly IOtpService _otpService;
    private bool _isOtpSent = false;
    private bool _isOtpVerified = false;
    private string _currentOtp = "";
    private CancellationTokenSource? _countdownCts;

    public RegisterPage(IAuthService authService, IEmailService emailService, IOtpService otpService)
    {
        InitializeComponent();
        _authService = authService;
        _emailService = emailService;
        _otpService = otpService;
        OtpEntry.TextChanged += OtpEntry_TextChanged;
    }

    private async void OnRegisterClicked(object? sender, EventArgs e)
    {
        var fullName = FullNameEntry.Text ?? string.Empty;
        var email = EmailEntry.Text ?? string.Empty;
        var password = PasswordEntry.Text ?? string.Empty;
        var confirmPassword = ConfirmPasswordEntry.Text ?? string.Empty;
        var otp = OtpEntry.Text ?? string.Empty;

        if (!Validators.CheckRequired(fullName))
        {
            await DisplayAlertAsync("Error", "Full name is required.", "OK");
            return;
        }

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

        if (!Validators.PasswordsMatch(password, confirmPassword))
        {
            await DisplayAlertAsync("Error", "Passwords do not match.", "OK");
            return;
        }

        // Check if OTP is verified
        if (!_isOtpVerified)
        {
            // Try to verify OTP if entered
            if (!string.IsNullOrEmpty(otp) && otp.Length == 6)
            {
                VerifyOtp();
                if (!_isOtpVerified)
                    return;
            }
            else
            {
                await DisplayAlertAsync("Error", "Please enter and verify the 6-digit OTP sent to your email.", "OK");
                return;
            }
        }

        var user = new User
        {
            FullName = fullName,
            Email = email,
            Role = "User"
        };

        var success = await _authService.RegisterAsync(user, password);

        if (!success)
        {
            await DisplayAlertAsync("Error", "Registration failed. Email may already be used.", "OK");
            return;
        }

        await DisplayAlertAsync("Success", "Registered! You can now login.", "OK");
        await Shell.Current.GoToAsync("..");
    }

    private async void OnSendOtpClicked(object? sender, EventArgs e)
    {
        var email = EmailEntry.Text?.Trim() ?? string.Empty;
        var fullName = FullNameEntry.Text?.Trim() ?? "User";

        if (!Validators.CheckRequired(email) || !Validators.IsValidEmail(email))
        {
            await DisplayAlertAsync("Error", "Please enter a valid email.", "OK");
            return;
        }

        // Check rate limiting
        if (!_otpService.CanSendOtp(email))
        {
            var remaining = _otpService.GetRemainingSeconds(email);
            await DisplayAlertAsync("Please Wait", $"You can request a new OTP in {remaining} seconds.", "OK");
            return;
        }

        // Disable button immediately to prevent double-clicks
        SendOtpButton.IsEnabled = false;
        SendOtpButton.Text = "Sending...";

        try
        {
            // Generate OTP
            _currentOtp = _otpService.GenerateOtp();
            _otpService.StoreOtp(email, _currentOtp);

            // Send email via the interface (no concrete cast needed)
            var emailSent = await _emailService.SendOtpEmailAsync(email, _currentOtp, fullName);

            if (emailSent)
            {
                _isOtpSent = true;
                OtpEntry.IsEnabled = true;

                MainThread.BeginInvokeOnMainThread(() =>
                {
                    SendOtpButton.Text = "Sent!";
                    SendOtpButton.IsEnabled = false;
                    OtpStatusLabel.Text = "OTP sent! Check your email (expires in 10 min)";
                    OtpStatusLabel.TextColor = Colors.Green;
                    OtpStatusLabel.IsVisible = true;
                    ResendSection.IsVisible = true;
                });

                // Start countdown for resend
                _ = StartResendCountdownAsync();
            }
            else
            {
                // Get detailed error from email service
                var errorDetail = (_emailService is EmailService es) ? es.LastError : "Unknown error";
                System.Diagnostics.Debug.WriteLine($"[RegisterPage] OTP send failed: {errorDetail}");

                MainThread.BeginInvokeOnMainThread(() =>
                {
                    SendOtpButton.Text = "Send OTP";
                    SendOtpButton.IsEnabled = true;
                });
                await DisplayAlertAsync("Error", $"Failed to send OTP.\n\n{errorDetail}", "OK");
                _otpService.RemoveOtp(email);
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[RegisterPage] SendOTP error: {ex.Message}");
            MainThread.BeginInvokeOnMainThread(() =>
            {
                SendOtpButton.Text = "Send OTP";
                SendOtpButton.IsEnabled = true;
            });
            await DisplayAlertAsync("Error", "An unexpected error occurred. Please try again.", "OK");
            _otpService.RemoveOtp(email);
        }
    }

    private async Task StartResendCountdownAsync()
    {
        // Cancel any previous countdown
        _countdownCts?.Cancel();
        _countdownCts = new CancellationTokenSource();
        var token = _countdownCts.Token;

        try
        {
            for (int i = 60; i > 0; i--)
            {
                await Task.Delay(1000, token);
                if (!_isOtpSent || _isOtpVerified || token.IsCancellationRequested)
                    return;

                var seconds = i; // capture for closure
                MainThread.BeginInvokeOnMainThread(() =>
                {
                    ResendOtpButton.Text = $"Resend ({seconds}s)";
                    ResendOtpButton.IsEnabled = false;
                });
            }

            MainThread.BeginInvokeOnMainThread(() =>
            {
                ResendOtpButton.Text = "Resend";
                ResendOtpButton.IsEnabled = true;
                SendOtpButton.IsEnabled = true;
                SendOtpButton.Text = "Send OTP";
            });
        }
        catch (TaskCanceledException)
        {
            // Countdown was cancelled, no action needed
        }
    }

    private async void OnResendOtpClicked(object? sender, EventArgs e)
    {
        _isOtpSent = false;
        _isOtpVerified = false;
        _countdownCts?.Cancel();

        MainThread.BeginInvokeOnMainThread(() =>
        {
            RegisterButton.IsEnabled = false;
            OtpEntry.Text = string.Empty;
        });

        OnSendOtpClicked(sender, e);
    }

    private void VerifyOtp()
    {
        var email = EmailEntry.Text?.Trim() ?? string.Empty;
        var enteredOtp = OtpEntry.Text?.Trim() ?? string.Empty;

        if (string.IsNullOrEmpty(enteredOtp)) return;

        var isValid = _otpService.VerifyOtp(email, enteredOtp);

        MainThread.BeginInvokeOnMainThread(() =>
        {
            if (isValid)
            {
                _isOtpVerified = true;
                _countdownCts?.Cancel();
                OtpStatusLabel.Text = "✓ Email verified!";
                OtpStatusLabel.TextColor = Colors.Green;
                OtpEntry.IsEnabled = false;
                SendOtpButton.IsEnabled = false;
                ResendSection.IsVisible = false;
                RegisterButton.IsEnabled = true;
            }
            else
            {
                OtpStatusLabel.Text = "Invalid OTP. Please try again.";
                OtpStatusLabel.TextColor = Colors.Red;
                OtpStatusLabel.IsVisible = true;
            }
        });
    }

    private void OtpEntry_TextChanged(object? sender, TextChangedEventArgs e)
    {
        if (e.NewTextValue?.Length == 6 && _isOtpSent && !_isOtpVerified)
        {
            VerifyOtp();
        }
    }

    private async void OnBackToLoginClicked(object? sender, EventArgs e)
    {
        _countdownCts?.Cancel();
        await Shell.Current.GoToAsync("..");
    }
}
