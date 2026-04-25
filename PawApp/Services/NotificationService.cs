using Plugin.LocalNotification;

namespace PawApp.Services;

public interface INotificationService
{
    void ScheduleStayEndNotification(string bookingId, string petName, DateTime expectedEndTime);
    void CancelStayNotification(string bookingId);
    void ShowStayFinishedNotification(string bookingId, string petName);
}

public class NotificationService : INotificationService
{
    public void ScheduleStayEndNotification(string bookingId, string petName, DateTime expectedEndTime)
    {
        try
        {
            // Cancel any existing notification first
            CancelStayNotification(bookingId);

            // Only schedule if end time is in the future
            if (expectedEndTime <= DateTime.Now)
            {
                System.Diagnostics.Debug.WriteLine($"[Notification] Not scheduling - end time {expectedEndTime} is in the past");
                return;
            }

            var notification = new NotificationRequest
            {
                NotificationId = GetNotificationId(bookingId),
                Title = "Pet Stay Finished",
                Description = $"Pet {petName}'s stay time has finished.",
                Schedule = new NotificationRequestSchedule
                {
                    NotifyTime = expectedEndTime
                }
            };

            LocalNotificationCenter.Current.Show(notification);
            System.Diagnostics.Debug.WriteLine($"[Notification] Scheduled for {petName} at {expectedEndTime}");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[Notification] Failed to schedule: {ex.Message}");
        }
    }

    public void CancelStayNotification(string bookingId)
    {
        try
        {
            var notificationId = GetNotificationId(bookingId);
            LocalNotificationCenter.Current.Cancel(notificationId);
            System.Diagnostics.Debug.WriteLine($"[Notification] Cancelled for booking {bookingId}");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[Notification] Failed to cancel: {ex.Message}");
        }
    }

    public void ShowStayFinishedNotification(string bookingId, string petName)
    {
        // Kept for compatibility - immediate notification if needed
        try
        {
            var notification = new NotificationRequest
            {
                NotificationId = GetNotificationId(bookingId),
                Title = "Pet Stay Finished",
                Description = $"Pet {petName}'s stay time has finished.",
                Schedule = new NotificationRequestSchedule
                {
                    NotifyTime = DateTime.Now.AddSeconds(1)
                }
            };
            LocalNotificationCenter.Current.Show(notification);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[Notification] Failed to show immediate: {ex.Message}");
        }
    }

    private static int GetNotificationId(string bookingId)
    {
        return Math.Abs(bookingId.GetHashCode());
    }
}
