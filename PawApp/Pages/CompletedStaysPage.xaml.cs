using PawApp.Shared.Interfaces;
using PawApp.Shared.Models;

namespace PawApp.Pages;

public partial class CompletedStaysPage : ContentPage
{
    private readonly IBookingService _bookingService;
    private readonly IAuthService _authService;

    public CompletedStaysPage(IBookingService bookingService, IAuthService authService)
    {
        InitializeComponent();
        _bookingService = bookingService;
        _authService = authService;
        
        ReceiptOverlay.Closed += (s, e) => 
        {
            ReceiptOverlay.IsVisible = false;
        };
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await LoadCompletedStaysAsync();
    }

    private async Task LoadCompletedStaysAsync()
    {
        var allBookings = await _bookingService.GetAllBookingsAsync();
        
        // Only show main bookings, not raw extensions
        var completedStays = allBookings
            .Where(b => b.Status == "Completed" && b.RequestType != "Extension")
            .OrderByDescending(b => b.StartDate)
            .ToList();

        CompletedStaysCollection.ItemsSource = completedStays;
    }

    private async void OnViewReceiptClicked(object? sender, EventArgs e)
    {
        if (sender is Button button && button.CommandParameter is Booking parentStay)
        {
            // Fetch all bookings to find any approved/completed extensions tied to this stay
            var allBookings = await _bookingService.GetAllBookingsAsync();
            var extensions = allBookings
                .Where(b => b.ParentBookingId == parentStay.Id && b.RequestType == "Extension" && b.Status != "Rejected" && b.Status != "Cancelled")
                .ToList();

            // Fetch owner name
            string ownerName = "Unknown Owner";
            string ownerEmail = "Unknown Email";
            if (!string.IsNullOrEmpty(parentStay.OwnerId))
            {
                var owner = await _authService.GetUserByIdAsync(parentStay.OwnerId);
                if (owner != null) 
                {
                    ownerName = owner.FullName ?? "Unknown Owner";
                    ownerEmail = owner.Email ?? "Unknown Email";
                }
            }

            // Populate and show
            ReceiptOverlay.PopulateReceipt(parentStay, extensions, ownerName, ownerEmail);
            ReceiptOverlay.IsVisible = true;
        }
    }
}
