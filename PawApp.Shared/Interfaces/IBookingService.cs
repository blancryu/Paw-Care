using PawApp.Shared.Models;

namespace PawApp.Shared.Interfaces;

public interface IBookingService
{
    Task<bool> CreateBookingAsync(Booking booking);
    Task<List<Booking>> GetBookingsByOwnerAsync(string ownerId);
    Task<List<Booking>> GetAllBookingsAsync();
    Task<bool> UpdateBookingStatusAsync(string bookingId, string newStatus);
    Task<bool> HasPendingExtensionAsync(string parentBookingId);
    Task<bool> DeleteBookingAsync(string bookingId);
    
    // Stay Management
    Task<bool> StartStayAsync(string bookingId, DateTime actualStartTime, DateTime expectedEndTime);
    Task<bool> PauseStayAsync(string bookingId, DateTime pausedAt);
    Task<bool> ResumeStayAsync(string bookingId, DateTime resumedAt);
    Task<bool> ExtendStayAsync(string bookingId, int additionalHours, bool createBillingRecord = false);
}
