using PawApp.Services;
using PawApp.Shared.Interfaces;
using PawApp.Shared.Models;
using PawApp.Views;

namespace PawApp.Pages;

public partial class DashboardPage : ContentPage
{
    private readonly IAuthService _authService;
    private readonly IPetService _petService;
    private readonly IBookingService _bookingService;
    private readonly OnboardingService _onboardingService;

    // ── Session guard ─────────────────────────────────────────────────────────
    // Prevents onboarding from being re-triggered during the same app session
    // (e.g. when the user switches tabs and returns to Home).
    private bool _onboardingShownThisSession = false;

    // Holds the user's current ongoing booking (used by Extend Stay).
    private Booking? _activeStay;

    public DashboardPage(
        IAuthService authService,
        IPetService petService,
        IBookingService bookingService,
        OnboardingService onboardingService)
    {
        InitializeComponent();
        _authService        = authService;
        _petService         = petService;
        _bookingService     = bookingService;
        _onboardingService  = onboardingService;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await LoadDashboardAsync();
        await CheckAndShowOnboardingAsync();
    }

    // ── Dashboard data load (unchanged from original) ─────────────────────────

    private async Task LoadDashboardAsync()
    {
        var user = await _authService.GetCurrentUserAsync();
        if (user == null) return;

        WelcomeLabel.Text = $"Welcome, {user.FullName ?? "User"}!";

        var pets = await _petService.GetPetsByOwnerAsync(user.Id!);
        PetCountLabel.Text = $"{pets.Count} Pet{(pets.Count != 1 ? "s" : "")}";

        var bookings = await _bookingService.GetBookingsByOwnerAsync(user.Id!);
        BookingCountLabel.Text = $"{bookings.Count} Booking{(bookings.Count != 1 ? "s" : "")}";

        // ── Extend Stay card visibility ───────────────────────────────────────
        // Show the card only when the user has an ongoing booking that does NOT
        // already have a pending extension request.
        _activeStay = bookings.FirstOrDefault(
            b => b.Status == "Ongoing" && b.RequestType != "Extension");

        if (_activeStay?.Id != null)
        {
            bool hasPending = await _bookingService.HasPendingExtensionAsync(_activeStay.Id);
            ExtendStayCard.IsVisible = !hasPending;
        }
        else
        {
            ExtendStayCard.IsVisible = false;
        }
    }

    // ── Onboarding orchestration ──────────────────────────────────────────────

    private async Task CheckAndShowOnboardingAsync()
    {
        // Prevent duplicate overlays on repeated OnAppearing calls in the same session
        if (_onboardingShownThisSession) return;

        var user = await _authService.GetCurrentUserAsync();
        if (user?.Id == null) return;

        if (!_onboardingService.ShouldShowOnboarding(user.Id)) return;

        // Mark as shown for this session immediately to prevent re-entry
        _onboardingShownThisSession = true;

        await ShowWelcomePopupAsync(user.Id);
    }

    // ── Step 1: Welcome popup ─────────────────────────────────────────────────

    private async Task ShowWelcomePopupAsync(string userId)
    {
        var tcs = new TaskCompletionSource<bool>(); // true = proceed, false = skip

        var popup = new OnboardingWelcomePopup();

        popup.StartWalkthroughRequested += (_, _) => tcs.TrySetResult(true);
        popup.SkipRequested             += (_, _) => tcs.TrySetResult(false);

        // Inject popup into the page root Grid (it stacks above the ScrollView)
        AddOverlayToPage(popup);

        // Short fade-in
        popup.Opacity = 0;
        await popup.FadeToAsync(1, 250);

        bool proceed = await tcs.Task;

        await popup.FadeToAsync(0, 200);
        RemoveOverlayFromPage(popup);

        if (proceed)
            await ShowWalkthroughAsync(userId);
        else
            CompleteOnboarding(userId);
    }

    // ── Step 2: Guided tooltip walkthrough ────────────────────────────────────

    private async Task ShowWalkthroughAsync(string userId)
    {
        var steps = new List<OnboardingStep>
        {
            new() { Title = "Add Pet",     Body = "Register your pet here.",                    Target = AddPetCard     },
            new() { Title = "My Pets",     Body = "View and manage your registered pets.",       Target = MyPetsCard     },
            new() { Title = "Book Stay",   Body = "Schedule a pet boarding stay here.",          Target = BookStayCard   },
            new() { Title = "My Bookings", Body = "Track and review your booking status.",       Target = MyBookingsCard },
        };

        var tcs = new TaskCompletionSource<bool>(); // true = finished, false = skipped

        var overlay = new OnboardingOverlay();
        overlay.WalkthroughFinished += (_, _) => tcs.TrySetResult(true);
        overlay.WalkthroughSkipped  += (_, _) => tcs.TrySetResult(false);

        // Inject precisely into the scroll content so it scrolls with the page
        overlay.HorizontalOptions = LayoutOptions.Fill;
        overlay.VerticalOptions   = LayoutOptions.Fill;
        ScrollContentLayout.Add(overlay);

        // Start must be called after the overlay is in the visual tree
        await overlay.StartAsync(steps);

        bool finished = await tcs.Task;

        await overlay.FadeToAsync(0, 200);
        ScrollContentLayout.Remove(overlay);

        if (finished)
            await ShowOvertimePrecautionAsync(userId);
        else
            CompleteOnboarding(userId);
    }

    // ── Step 3: Overtime precaution popup (shown after Finish) ───────────────

    private async Task ShowOvertimePrecautionAsync(string userId)
    {
        var tcs = new TaskCompletionSource<bool>();
        var popup = new OvertimeNoticePopup();
        
        popup.Acknowledged += (_, _) => tcs.TrySetResult(true);

        AddOverlayToPage(popup);
        popup.Opacity = 0;
        await popup.FadeToAsync(1, 250);

        await tcs.Task;

        await popup.FadeToAsync(0, 200);
        RemoveOverlayFromPage(popup);

        // Record that the user has seen the overtime notice
        _onboardingService.MarkOvertimeNoticeSeen(userId);

        CompleteOnboarding(userId);
    }

    // ── Completion ────────────────────────────────────────────────────────────

    private void CompleteOnboarding(string userId)
    {
        _onboardingService.MarkOnboardingCompleted(userId);
    }

    // ── Visual tree helpers ───────────────────────────────────────────────────

    /// <summary>
    /// Adds a ContentView as the last child of the root Grid so it renders on top.
    /// Stretches it to fill the entire page using AbsoluteLayout-style fill flags.
    /// </summary>
    private void AddOverlayToPage(ContentView overlay)
    {
        // The root Grid is the direct child of the ContentPage
        if (Content is Grid rootGrid)
        {
            overlay.HorizontalOptions = LayoutOptions.Fill;
            overlay.VerticalOptions   = LayoutOptions.Fill;
            rootGrid.Add(overlay);
        }
    }

    private void RemoveOverlayFromPage(ContentView overlay)
    {
        if (Content is Grid rootGrid)
            rootGrid.Remove(overlay);
    }

    // ── Navigation handlers ──────────────────────────────────────────────────

    private async Task<bool> EnsureProfileCompleteAsync()
    {
        var user = await _authService.GetCurrentUserAsync();
        if (user?.Id == null) return false;

        // Fetch full profile directly
        var profile = await _authService.GetFullProfileAsync(user.Id);
        if (profile == null) return false;

        bool isComplete = !string.IsNullOrWhiteSpace(profile.Phone) &&
                          !string.IsNullOrWhiteSpace(profile.Address) &&
                          !string.IsNullOrWhiteSpace(profile.EmergencyContactName) &&
                          !string.IsNullOrWhiteSpace(profile.EmergencyContactNumber);

        if (!isComplete)
        {
            await this.DisplayAlertAsync(
                "Profile Incomplete",
                "Please fill up your Phone, Address, and Emergency Contact information in the Profile page before proceeding.",
                "OK");
            
            // Navigate the user to the Profile page using the correct Tab route
            await Shell.Current.GoToAsync("//CustomerProfilePage");
            return false;
        }

        return true;
    }

    private async void OnAddPetClicked(object? sender, EventArgs e)
    {
        if (await EnsureProfileCompleteAsync())
        {
            await Shell.Current.GoToAsync(nameof(AddPetPage));
        }
    }

    private async void OnMyPetsClicked(object? sender, EventArgs e)
    {
        await Shell.Current.GoToAsync("//MyPetsPage");
    }

    private async void OnBookStayClicked(object? sender, EventArgs e)
    {
        if (await EnsureProfileCompleteAsync())
        {
            await Shell.Current.GoToAsync(nameof(BookStayPage));
        }
    }

    private async void OnViewBookingsClicked(object? sender, EventArgs e)
    {
        await Shell.Current.GoToAsync("//BookingStatusPage");
    }

    // ── Extend Stay ───────────────────────────────────────────────────────────

    private async void OnExtendStayClicked(object? sender, EventArgs e)
    {
        if (_activeStay?.Id == null) return;

        // Re-check: guard against duplicate extension if user tapped quickly
        bool hasPending = await _bookingService.HasPendingExtensionAsync(_activeStay.Id);
        if (hasPending)
        {
            ExtendStayCard.IsVisible = false;
            await this.DisplayAlertAsync(
                "Already Pending",
                "You already have a pending extension request for this stay. Please wait for it to be reviewed.",
                "OK");
            return;
        }

        var tcs = new TaskCompletionSource<(int Hours, string? Reason)?>();

        var popup = new ExtendStayPopup();
        popup.SetPetName(_activeStay.PetName ?? "your pet");

        popup.Submitted += (_, args) => tcs.TrySetResult(args);
        popup.Cancelled += (_, _)    => tcs.TrySetResult(null);

        AddOverlayToPage(popup);
        popup.Opacity = 0;
        await popup.FadeToAsync(1, 200);

        var result = await tcs.Task;

        await popup.FadeToAsync(0, 180);
        RemoveOverlayFromPage(popup);

        if (result == null) return; // User cancelled

        var (hours, reason) = result.Value;

        // Build the extension booking record
        var extensionBooking = new Booking
        {
            RequestType     = "Extension",
            ParentBookingId = _activeStay.Id,
            OwnerId         = _activeStay.OwnerId,
            PetId           = _activeStay.PetId,
            PetName         = _activeStay.PetName,
            Hours           = hours,
            Reason          = reason,
            CostPerHour     = _activeStay.CostPerHour,
            TotalCost       = _activeStay.CostPerHour * hours,
            StartDate       = DateTime.Now,
            DropOffTime     = TimeSpan.Zero,
            Status          = "Pending"
        };

        var success = await _bookingService.CreateBookingAsync(extensionBooking);

        if (success)
        {
            // Hide the card immediately — request is now pending
            ExtendStayCard.IsVisible = false;
            await this.DisplayAlertAsync(
                "Request Submitted",
                $"Your extension request for {_activeStay.PetName} has been submitted. The admin will review it shortly.",
                "OK");
        }
        else
        {
            await this.DisplayAlertAsync(
                "Error",
                "Failed to submit the extension request. Please try again.",
                "OK");
        }
    }
}
