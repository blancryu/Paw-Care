namespace PawApp.Shared.Models;

public class Booking
{
    public string? Id { get; set; }
    public string? PetId { get; set; }
    public string? PetName { get; set; }
    public string? OwnerId { get; set; }
    public DateTime StartDate { get; set; }
    public TimeSpan DropOffTime { get; set; }
    public int Hours { get; set; }
    public decimal CostPerHour { get; set; }
    public decimal TotalCost { get; set; }
    public string? Status { get; set; }

    // --- Stay Management Fields ---
    public DateTime? ActualStartTime { get; set; }
    public DateTime? ExpectedEndTime { get; set; }
    public bool IsPaused { get; set; }
    public DateTime? PausedAt { get; set; }
    public string RequestType { get; set; } = "NewStay";
    public string? ParentBookingId { get; set; }
    public string? Reason { get; set; }
}
