using PawApp.Shared.Interfaces;
using PawApp.Shared.Models;

namespace PawApp.Pages;

public partial class PendingRequestsPage : ContentPage
{
    private readonly IBookingService _bookingService;

    public PendingRequestsPage(IBookingService bookingService)
    {
        InitializeComponent();
        _bookingService = bookingService;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await LoadPendingRequestsAsync();
    }

    private async Task LoadPendingRequestsAsync()
    {
        var allBookings = await _bookingService.GetAllBookingsAsync();
        var pendingBookings = allBookings
            .Where(b => b.Status == "Pending")
            .OrderBy(b => b.StartDate)
            .ToList();

        RequestsCollection.ItemsSource = pendingBookings;
    }

    private async void OnApproveClicked(object? sender, EventArgs e)
    {
        if (sender is Button button && button.BindingContext is Booking booking && booking.Id != null)
        {
            if (booking.RequestType == "Extension")
            {
                // ── Extension request approval ────────────────────────────────
                // Validate that we have a parent booking id and at least 1 hour
                if (string.IsNullOrWhiteSpace(booking.ParentBookingId))
                {
                    await DisplayAlertAsync("Error", "This extension request has no linked booking. It cannot be approved.", "OK");
                    return;
                }

                if (booking.Hours <= 0)
                {
                    await DisplayAlertAsync("Error", "Invalid hours on extension request.", "OK");
                    return;
                }

                // Step 1: Extend the parent stay's ExpectedEndTime
                var extendSuccess = await _bookingService.ExtendStayAsync(booking.ParentBookingId, booking.Hours);
                if (!extendSuccess)
                {
                    await DisplayAlertAsync("Error",
                        "Failed to extend the stay timer. The extension request has NOT been approved. Please try again.",
                        "OK");
                    return;
                }

                // Step 2: Mark the extension request itself as Approved
                var statusSuccess = await _bookingService.UpdateBookingStatusAsync(booking.Id, "Approved");
                if (statusSuccess)
                {
                    await DisplayAlertAsync("Success",
                        $"Extension approved! {booking.PetName}'s stay has been extended by {booking.Hours} hour(s).",
                        "OK");
                    await LoadPendingRequestsAsync();
                }
                else
                {
                    // ExtendStayAsync already succeeded — warn admin but don't block
                    await DisplayAlertAsync("Partial Success",
                        "The stay was extended but the request status could not be updated. Please check the pending list.",
                        "OK");
                    await LoadPendingRequestsAsync();
                }
            }
            else
            {
                // ── Normal new-stay approval ──────────────────────────────────
                var success = await _bookingService.UpdateBookingStatusAsync(booking.Id, "Approved");
                if (success)
                {
                    await DisplayAlertAsync("Success", $"Booking for {booking.PetName} approved.", "OK");
                    await LoadPendingRequestsAsync();
                }
                else
                {
                    await DisplayAlertAsync("Error", "Failed to approve booking. Please try again.", "OK");
                }
            }
        }
    }

    private async void OnRejectClicked(object? sender, EventArgs e)
    {
        if (sender is Button button && button.BindingContext is Booking booking && booking.Id != null)
        {
            bool confirm = await DisplayAlertAsync("Confirm", $"Reject booking for {booking.PetName}?", "Yes", "No");
            if (!confirm) return;

            var success = await _bookingService.UpdateBookingStatusAsync(booking.Id, "Rejected");
            if (success)
            {
                await DisplayAlertAsync("Success", "Booking rejected.", "OK");
                await LoadPendingRequestsAsync();
            }
            else
            {
                await DisplayAlertAsync("Error", "Failed to update status. Please try again.", "OK");
            }
        }
    }
}
