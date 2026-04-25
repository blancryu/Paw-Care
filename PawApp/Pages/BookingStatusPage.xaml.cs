using PawApp.Shared.Interfaces;
using PawApp.Shared.Models;

namespace PawApp.Pages;

public partial class BookingStatusPage : ContentPage
{
    private readonly IBookingService _bookingService;
    private readonly IAuthService _authService;

    public BookingStatusPage(IBookingService bookingService, IAuthService authService)
    {
        InitializeComponent();
        _bookingService = bookingService;
        _authService = authService;

        ReceiptOverlay.Closed += (s, e) => ReceiptOverlay.IsVisible = false;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await LoadBookingsAsync();
    }

    private async Task LoadBookingsAsync()
    {
        var user = await _authService.GetCurrentUserAsync();
        if (user == null) return;

        var bookings = await _bookingService.GetBookingsByOwnerAsync(user.Id!);
        
        // Only show non-extension bookings
        var viewModels = bookings
            .Where(b => b.RequestType != "Extension")
            .Select(b => new BookingViewModel
        {
            Booking = b,
            IsDeleteButtonVisible = b.Status == "Completed" || b.Status == "Cancelled",
            IsReceiptVisible = b.Status == "Completed"
        }).ToList();
        
        BookingsCollection.ItemsSource = viewModels;
    }

    private async void OnDeleteClicked(object? sender, EventArgs e)
    {
        if (sender is Button button && button.BindingContext is BookingViewModel viewModel)
        {
            var booking = viewModel.Booking;
            if (booking.Id == null) return;

            bool confirm = await DisplayAlertAsync(
                "Delete Booking", 
                $"Are you sure you want to delete the booking for {booking.PetName}?\n\nThis action cannot be undone.", 
                "Delete", 
                "Cancel");
            
            if (!confirm) return;

            var success = await _bookingService.DeleteBookingAsync(booking.Id);
            if (success)
            {
                await DisplayAlertAsync("Success", "Booking deleted successfully.", "OK");
                await LoadBookingsAsync();
            }
            else
            {
                await DisplayAlertAsync("Error", "Failed to delete booking. Please try again.", "OK");
            }
        }
    }

    private async void OnViewReceiptClicked(object? sender, EventArgs e)
    {
        if (sender is Button button && button.CommandParameter is Booking parentStay)
        {
            var user = await _authService.GetCurrentUserAsync();
            string ownerName = user?.FullName ?? "Unknown";
            string ownerEmail = user?.Email ?? "Unknown";

            // Fetch extensions linked to this booking
            var allBookings = await _bookingService.GetBookingsByOwnerAsync(user?.Id ?? "");
            var extensions = allBookings
                .Where(b => b.ParentBookingId == parentStay.Id && b.RequestType == "Extension" && b.Status != "Rejected" && b.Status != "Cancelled")
                .ToList();

            ReceiptOverlay.PopulateReceipt(parentStay, extensions, ownerName, ownerEmail);
            ReceiptOverlay.IsVisible = true;
        }
    }

    // ViewModel wrapper to expose Booking properties
    private class BookingViewModel
    {
        public Booking Booking { get; set; } = null!;
        public bool IsDeleteButtonVisible { get; set; }
        public bool IsReceiptVisible { get; set; }

        // Expose Booking properties for binding
        public string? PetName => Booking.PetName;
        public string? Status  => Booking.Status;   // kept for any raw usage
        public DateTime StartDate => Booking.StartDate;
        public int Hours => Booking.Hours;
        public decimal TotalCost => Booking.TotalCost;

        /// <summary>
        /// Customer-facing display label. Derived from stored fields; never writes to DB.
        ///   Approved + no ActualStartTime  → "Ongoing"       (queued, not started)
        ///   Ongoing  + IsPaused            → "Paused"
        ///   Ongoing  + ExpectedEndTime past → "Time Finished" (timer ran out)
        ///   Ongoing  + running             → "Active"
        ///   Completed                      → "Completed"
        ///   Cancelled                      → "Cancelled"
        /// </summary>
        public string DisplayStatus
        {
            get
            {
                return Booking.Status switch
                {
                    "Approved"  => "Ongoing",
                    "Ongoing"   => Booking.IsPaused
                                       ? "Paused"
                                       : (Booking.ExpectedEndTime.HasValue && Booking.ExpectedEndTime.Value <= DateTime.UtcNow)
                                           ? "Time Finished"
                                           : "Active",
                    "Completed" => "Completed",
                    "Cancelled" => "Cancelled",
                    _           => Booking.Status ?? "Unknown"
                };
            }
        }

        public Color DisplayStatusColor => DisplayStatus switch
        {
            "Ongoing"       => Color.FromArgb("#F59E0B"),  // amber  — queued
            "Active"        => Color.FromArgb("#22C55E"),  // green  — running
            "Paused"        => Color.FromArgb("#F59E0B"),  // amber  — paused
            "Time Finished" => Color.FromArgb("#EF4444"),  // red    — time up
            "Completed"     => Color.FromArgb("#3B82F6"),  // blue   — done
            "Cancelled"     => Color.FromArgb("#6B7280"),  // gray   — cancelled
            _               => Color.FromArgb("#6B7280")
        };
    }
}
