using PawApp.Shared.Interfaces;

namespace PawApp.Pages;

public partial class AdminDashboardPage : ContentPage
{
    private readonly IAuthService _authService;
    private readonly IBookingService _bookingService;

    public AdminDashboardPage(IAuthService authService, IBookingService bookingService)
    {
        InitializeComponent();
        _authService = authService;
        _bookingService = bookingService;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await LoadAdminDashboardAsync();
    }

    private async Task LoadAdminDashboardAsync()
    {
        var user = await _authService.GetCurrentUserAsync();
        if (user != null)
        {
            WelcomeLabel.Text = $"Welcome, Admin {user.FullName?.Split(' ').FirstOrDefault() ?? ""}!";
        }

        var allBookings = await _bookingService.GetAllBookingsAsync();
        
        System.Diagnostics.Debug.WriteLine($"[DASHBOARD DEBUG] Total bookings: {allBookings.Count}");
        foreach (var b in allBookings)
        {
            System.Diagnostics.Debug.WriteLine($"[DASHBOARD DEBUG] Booking: {b.PetName}, Status: {b.Status}, RequestType: '{b.RequestType}'");
        }
        
        PendingCountLabel.Text = allBookings.Count(b => b.Status == "Pending").ToString();
        // Only count actual stays, NOT approved extension requests
        var activeBookings = allBookings.Where(b => (b.Status == "Approved" || b.Status == "Ongoing") && b.RequestType != "Extension").ToList();
        System.Diagnostics.Debug.WriteLine($"[DASHBOARD DEBUG] Active bookings count: {activeBookings.Count}");
        ActiveCountLabel.Text = activeBookings.Count.ToString();
    }

    private async void OnPendingClicked(object? sender, EventArgs e)
    {
        await Shell.Current.GoToAsync("//PendingRequestsPage");
    }

    private async void OnOngoingClicked(object? sender, EventArgs e)
    {
        await Shell.Current.GoToAsync("//OngoingStaysPage");
    }

    private async void OnPetsInStoreClicked(object? sender, EventArgs e)
    {
        await Shell.Current.GoToAsync("//PetsInStorePage");
    }

    private async void OnCompletedClicked(object? sender, EventArgs e)
    {
        await Shell.Current.GoToAsync(nameof(CompletedStaysPage));
    }
}
