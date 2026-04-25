using PawApp.Services;
using PawApp.Shared.Interfaces;
using PawApp.Shared.Models;
using System.Collections.ObjectModel;
using System.ComponentModel;

namespace PawApp.Pages;

public partial class OngoingStaysPage : ContentPage, INotifyPropertyChanged
{
    private readonly IBookingService _bookingService;
    private readonly IAuthService _authService;
    private readonly PawApp.Services.INotificationService _notificationService;
    private IDispatcherTimer? _timer;
    private ObservableCollection<StayViewModel> _stays = new();
    private HashSet<string> _notifiedStays = new(); // Track stays that have been notified

    public OngoingStaysPage(IBookingService bookingService, IAuthService authService, PawApp.Services.INotificationService notificationService)
    {
        InitializeComponent();
        _bookingService = bookingService;
        _authService = authService;
        _notificationService = notificationService;
        BindingContext = this;
    }

    public ObservableCollection<StayViewModel> Stays => _stays;
    public bool IsEmpty => _stays.Count == 0;
    public bool HasItems => _stays.Count > 0;

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await LoadActiveStaysAsync();
        StartTimer();
        
        // Check notification permission (especially for Android 13+)
        await CheckNotificationPermissionAsync();
    }

    private async Task CheckNotificationPermissionAsync()
    {
        try
        {
            var status = await Permissions.CheckStatusAsync<Permissions.PostNotifications>();
            System.Diagnostics.Debug.WriteLine($"[Permission] Notification status: {status}");
            
            if (status != PermissionStatus.Granted)
            {
                status = await Permissions.RequestAsync<Permissions.PostNotifications>();
                System.Diagnostics.Debug.WriteLine($"[Permission] After request: {status}");
                
                if (status != PermissionStatus.Granted)
                {
                    await DisplayAlertAsync("Permission Needed", 
                        "Please enable notifications in Settings > Apps > PawApp > Notifications to receive stay finished alerts.", 
                        "OK");
                }
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[Permission] Error checking: {ex.Message}");
        }
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        StopTimer();
    }

    private void StartTimer()
    {
        _timer = Dispatcher.CreateTimer();
        _timer.Interval = TimeSpan.FromSeconds(1);
        _timer.Tick += OnTimerTick;
        _timer.Start();
    }

    private void StopTimer()
    {
        if (_timer != null)
        {
            _timer.Tick -= OnTimerTick;
            _timer.Stop();
            _timer = null;
        }
    }

    private void OnTimerTick(object? sender, EventArgs e)
    {
        // Update remaining time for all stays
        foreach (var stay in _stays)
        {
            stay.UpdateRemainingTime();
            
            // Check if time just finished and notify
            System.Diagnostics.Debug.WriteLine($"[TIMER] {stay.PetName}: TimeJustFinished={stay.TimeJustFinished}, Status={stay.Booking.Status}, Remaining={stay.RemainingTimeText}");
            
            if (stay.TimeJustFinished && stay.Booking.Id != null && !_notifiedStays.Contains(stay.Booking.Id))
            {
                System.Diagnostics.Debug.WriteLine($"[TIMER] Triggering notification for {stay.PetName}!");
                _notifiedStays.Add(stay.Booking.Id);
                _notificationService.ShowStayFinishedNotification(stay.Booking.Id, stay.PetName);
            }
        }
    }

    private async Task LoadActiveStaysAsync()
    {
        var allBookings = await _bookingService.GetAllBookingsAsync();
        System.Diagnostics.Debug.WriteLine($"[DATA DEBUG] Loaded {allBookings.Count} total bookings from Firestore");
        
        // Filter: Only actual stays, NOT approved extension requests
        var activeBookings = allBookings
            .Where(b => (b.Status == "Approved" || b.Status == "Ongoing") 
                        && b.RequestType != "Extension")
            .OrderBy(b => b.StartDate)
            .ToList();

        System.Diagnostics.Debug.WriteLine($"[DATA DEBUG] Filtered to {activeBookings.Count} active stays");

        var currentUser = await _authService.GetCurrentUserAsync();
        
        _stays.Clear();
        foreach (var booking in activeBookings)
        {
            System.Diagnostics.Debug.WriteLine($"[DATA DEBUG] Booking ID: {booking.Id}, PetName: {booking.PetName ?? "NULL"}, Hours: {booking.Hours}, Status: {booking.Status}, ExpectedEndTime: {booking.ExpectedEndTime}");
            
            // Fetch owner name
            string ownerName;
            if (booking.OwnerId == currentUser?.Id)
            {
                ownerName = currentUser?.FullName ?? "You";
            }
            else if (!string.IsNullOrEmpty(booking.OwnerId))
            {
                var owner = await _authService.GetUserByIdAsync(booking.OwnerId);
                ownerName = owner?.FullName ?? $"User {booking.OwnerId.Substring(0, Math.Min(8, booking.OwnerId.Length))}...";
            }
            else
            {
                ownerName = "Unknown";
            }
            
            _stays.Add(new StayViewModel(booking, ownerName));
        }
        
        // Notify UI of collection changes
        OnPropertyChanged(nameof(IsEmpty));
        OnPropertyChanged(nameof(HasItems));
    }

    private async void OnStartClicked(object? sender, EventArgs e)
    {
        if (sender is Button button && button.BindingContext is StayViewModel viewModel && viewModel.Booking.Id != null)
        {
            var booking = viewModel.Booking;
            var actualStartTime = DateTime.UtcNow;
            var expectedEndTime = actualStartTime.AddHours(booking.Hours);

            var success = await _bookingService.StartStayAsync(booking.Id, actualStartTime, expectedEndTime);
            if (success)
            {
                // Schedule notification for when stay ends (works even if app is closed)
                _notificationService.ScheduleStayEndNotification(booking.Id, booking.PetName ?? "Your pet", expectedEndTime.ToLocalTime());
                
                await DisplayAlertAsync("Success", $"Stay for {booking.PetName} started.", "OK");
                await LoadActiveStaysAsync();
            }
            else
            {
                await DisplayAlertAsync("Error", "Failed to start stay. Please try again.", "OK");
            }
        }
    }

    private async void OnPauseClicked(object? sender, EventArgs e)
    {
        System.Diagnostics.Debug.WriteLine($"[BUTTON DEBUG] Pause clicked, sender type: {sender?.GetType().Name}");
        if (sender is Button button)
        {
            System.Diagnostics.Debug.WriteLine($"[BUTTON DEBUG] Button BindingContext: {button.BindingContext?.GetType().Name}");
            if (button.BindingContext is StayViewModel viewModel)
            {
                System.Diagnostics.Debug.WriteLine($"[BUTTON DEBUG] ViewModel.Booking.Id: {viewModel.Booking.Id}, PetName: {viewModel.Booking.PetName}, Hours: {viewModel.Booking.Hours}");
                if (viewModel.Booking.Id != null)
                {
                    var booking = viewModel.Booking;
                    var pausedAt = DateTime.UtcNow;
                    var success = await _bookingService.PauseStayAsync(booking.Id, pausedAt);
                    if (success)
                    {
                        // Cancel notification while paused
                        _notificationService.CancelStayNotification(booking.Id);
                        
                        await DisplayAlertAsync("Success", $"Stay for {booking.PetName} paused.", "OK");
                        await LoadActiveStaysAsync();
                    }
                    else
                    {
                        await DisplayAlertAsync("Error", "Failed to pause stay. Please try again.", "OK");
                    }
                }
            }
            else
            {
                System.Diagnostics.Debug.WriteLine($"[BUTTON DEBUG] BindingContext is not StayViewModel, it's: {button.BindingContext?.GetType().Name ?? "null"}");
            }
        }
    }

    private async void OnResumeClicked(object? sender, EventArgs e)
    {
        if (sender is Button button && button.BindingContext is StayViewModel viewModel && viewModel.Booking.Id != null)
        {
            var booking = viewModel.Booking;
            var resumedAt = DateTime.UtcNow;
            var success = await _bookingService.ResumeStayAsync(booking.Id, resumedAt);
            if (success)
            {
                // Get updated booking and reschedule notification
                var updatedBooking = await _bookingService.GetAllBookingsAsync().ContinueWith(t => 
                    t.Result.FirstOrDefault(b => b.Id == booking.Id));
                
                if (updatedBooking?.ExpectedEndTime != null)
                {
                    _notificationService.ScheduleStayEndNotification(booking.Id, booking.PetName ?? "Your pet", updatedBooking.ExpectedEndTime.Value.ToLocalTime());
                }
                
                await DisplayAlertAsync("Success", $"Stay for {booking.PetName} resumed. End time adjusted.", "OK");
                await LoadActiveStaysAsync();
            }
            else
            {
                await DisplayAlertAsync("Error", "Failed to resume stay. Please try again.", "OK");
            }
        }
    }

    private async void OnExtendClicked(object? sender, EventArgs e)
    {
        if (sender is Button button && button.BindingContext is StayViewModel viewModel && viewModel.Booking.Id != null)
        {
            var booking = viewModel.Booking;
            var result = await DisplayPromptAsync(
                "Extend Stay", 
                "How many hours to add?", 
                "Extend", 
                "Cancel", 
                "Enter hours", 
                keyboard: Keyboard.Numeric);
            
            if (string.IsNullOrWhiteSpace(result) || !int.TryParse(result, out var additionalHours) || additionalHours <= 0)
            {
                return;
            }

            // Pass true to create an automatic billing record for the receipt
            var success = await _bookingService.ExtendStayAsync(booking.Id, additionalHours, true);
            if (success)
            {
                // Get updated booking and reschedule notification
                var updatedBooking = await _bookingService.GetAllBookingsAsync().ContinueWith(t => 
                    t.Result.FirstOrDefault(b => b.Id == booking.Id));
                
                if (updatedBooking?.ExpectedEndTime != null)
                {
                    _notificationService.ScheduleStayEndNotification(booking.Id, booking.PetName ?? "Your pet", updatedBooking.ExpectedEndTime.Value.ToLocalTime());
                }
                
                await DisplayAlertAsync("Success", $"Stay for {booking.PetName} extended by {additionalHours} hours.", "OK");
                await LoadActiveStaysAsync();
            }
            else
            {
                await DisplayAlertAsync("Error", "Failed to extend stay. Please try again.", "OK");
            }
        }
    }

    private async void OnCompleteClicked(object? sender, EventArgs e)
    {
        if (sender is Button button && button.BindingContext is StayViewModel viewModel && viewModel.Booking.Id != null)
        {
            var booking = viewModel.Booking;
            // Check if complete is allowed
            if (!viewModel.CanComplete)
            {
                await DisplayAlertAsync("Not Allowed", "Can only complete when time is up or stay is paused.", "OK");
                return;
            }

            bool confirm = await DisplayAlertAsync("Confirm", $"Mark {booking.PetName}'s stay as completed?", "Yes", "No");
            if (!confirm) return;

            var success = await _bookingService.UpdateBookingStatusAsync(booking.Id, "Completed");
            if (success)
            {
                // Cancel the scheduled notification
                _notificationService.CancelStayNotification(booking.Id);
                
                await DisplayAlertAsync("Success", "Stay marked as completed.", "OK");
                await LoadActiveStaysAsync();
            }
            else
            {
                await DisplayAlertAsync("Error", "Failed to complete stay. Please try again.", "OK");
            }
        }
    }

    private async void OnCancelClicked(object? sender, EventArgs e)
    {
        System.Diagnostics.Debug.WriteLine($"[BUTTON DEBUG] Cancel clicked, sender type: {sender?.GetType().Name}");
        if (sender is Button button)
        {
            System.Diagnostics.Debug.WriteLine($"[BUTTON DEBUG] Cancel Button BindingContext: {button.BindingContext?.GetType().Name}");
            if (button.BindingContext is StayViewModel viewModel && viewModel.Booking.Id != null)
            {
                var booking = viewModel.Booking;
                bool confirm = await DisplayAlertAsync("Confirm", $"Cancel {booking.PetName}'s stay? This cannot be undone.", "Yes", "No");
                if (!confirm) return;

                var success = await _bookingService.UpdateBookingStatusAsync(booking.Id, "Cancelled");
                if (success)
                {
                    // Cancel the scheduled notification
                    _notificationService.CancelStayNotification(booking.Id);
                    
                    await DisplayAlertAsync("Success", "Stay cancelled.", "OK");
                    await LoadActiveStaysAsync();
                }
                else
                {
                    await DisplayAlertAsync("Error", "Failed to cancel stay. Please try again.", "OK");
                }
            }
        }
    }

    // ViewModel for each stay with computed properties for UI
    public class StayViewModel : INotifyPropertyChanged
    {
        private readonly string _ownerName;

        public StayViewModel(Booking booking, string ownerName)
        {
            Booking = booking;
            _ownerName = ownerName;
            UpdateRemainingTime();
        }

        public Booking Booking { get; }

        public string PetName => Booking.PetName ?? "Unknown";
        public string OwnerName => _ownerName;

        /// <summary>
        /// Derived display label. Never touches the stored Booking.Status value.
        /// Rules (evaluated in priority order):
        ///   Approved + no ActualStartTime  → "Ongoing"   (placed in queue, not yet started)
        ///   Ongoing  + IsPaused            → "Paused"
        ///   Ongoing  + remaining ≤ 0       → "Time Finished"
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
                    "Approved"  => "Ongoing",          // approved but Start not clicked yet
                    "Ongoing"   => Booking.IsPaused
                                       ? "Paused"
                                       : GetRemainingTime() <= TimeSpan.Zero
                                           ? "Time Finished"
                                           : "Active",
                    "Completed" => "Completed",
                    "Cancelled" => "Cancelled",
                    _           => Booking.Status ?? "Unknown"
                };
            }
        }

        public Color DisplayStatusColor => GetDisplayStatusColor(DisplayStatus);
        
        public string RemainingTimeText { get; private set; } = "--:--:--";
        public Color TimerColor { get; private set; } = Colors.Gray;
        public bool TimeJustFinished { get; private set; } = false;
        private bool _wasTimeUp = false;
        
        public string ActualStartTimeText => Booking.ActualStartTime?.ToLocalTime().ToString("g") ?? "Not started";
        public string ExpectedEndTimeText => Booking.ExpectedEndTime?.ToLocalTime().ToString("g") ?? "--";

        // Button visibility logic
        public bool CanStart => Booking.Status == "Approved" && !Booking.ActualStartTime.HasValue;
        public bool CanPause => Booking.Status == "Ongoing" && !Booking.IsPaused && Booking.ExpectedEndTime.HasValue && GetRemainingTime() > TimeSpan.Zero;
        public bool CanResume => Booking.IsPaused;
        public bool CanExtend => (Booking.IsPaused || (Booking.Status == "Ongoing" && GetRemainingTime() <= TimeSpan.Zero)) && Booking.Status != "Completed";
        public bool CanComplete => Booking.Status == "Ongoing" && (GetRemainingTime() <= TimeSpan.Zero || Booking.IsPaused);

        public void UpdateRemainingTime()
        {
            var remaining = GetRemainingTime();
            
            // Track if time just finished (was positive, now zero or negative)
            bool isTimeUp = remaining <= TimeSpan.Zero;
            TimeJustFinished = isTimeUp && !_wasTimeUp && Booking.Status == "Ongoing";
            
            System.Diagnostics.Debug.WriteLine($"[TIMER DEBUG] {PetName}: remaining={remaining}, isTimeUp={isTimeUp}, _wasTimeUp={_wasTimeUp}, Status={Booking.Status}, TimeJustFinished={TimeJustFinished}");
            
            _wasTimeUp = isTimeUp;
            
            // For approved stays that haven't started, show the booked hours
            if (!Booking.ExpectedEndTime.HasValue && Booking.Status == "Approved" && Booking.Hours > 0)
            {
                var bookedDuration = TimeSpan.FromHours(Booking.Hours);
                RemainingTimeText = $"{bookedDuration.Hours:D2}:{bookedDuration.Minutes:D2}:{bookedDuration.Seconds:D2}";
                TimerColor = Colors.Blue; // Blue to indicate it's the booked time, not counting down yet
            }
            else if (remaining <= TimeSpan.Zero)
            {
                RemainingTimeText = "00:00:00";
                TimerColor = Colors.Red;
            }
            else
            {
                RemainingTimeText = $"{remaining.Hours:D2}:{remaining.Minutes:D2}:{remaining.Seconds:D2}";
                TimerColor = remaining.TotalMinutes < 30 ? Colors.Orange : Colors.Green;
            }

            OnPropertyChanged(nameof(RemainingTimeText));
            OnPropertyChanged(nameof(TimerColor));
            OnPropertyChanged(nameof(CanPause));
            OnPropertyChanged(nameof(CanExtend));
            OnPropertyChanged(nameof(CanComplete));
            // Badge must refresh on every tick so "Active" → "Time Finished" transitions live
            OnPropertyChanged(nameof(DisplayStatus));
            OnPropertyChanged(nameof(DisplayStatusColor));
        }

        private TimeSpan GetRemainingTime()
        {
            if (!Booking.ExpectedEndTime.HasValue)
            {
                System.Diagnostics.Debug.WriteLine($"[TIMER DEBUG] No ExpectedEndTime for booking {Booking.Id}");
                return TimeSpan.Zero;
            }

            if (Booking.IsPaused && Booking.PausedAt.HasValue)
            {
                // When paused, calculate remaining time from when pause occurred
                var timeRemainingAtPause = Booking.ExpectedEndTime.Value - Booking.PausedAt.Value;
                System.Diagnostics.Debug.WriteLine($"[TIMER DEBUG] Paused booking {Booking.Id}: ExpectedEnd={Booking.ExpectedEndTime}, PausedAt={Booking.PausedAt}, RemainingAtPause={timeRemainingAtPause}");
                return timeRemainingAtPause > TimeSpan.Zero ? timeRemainingAtPause : TimeSpan.Zero;
            }

            // Normal countdown
            var remaining = Booking.ExpectedEndTime.Value - DateTime.UtcNow;
            System.Diagnostics.Debug.WriteLine($"[TIMER DEBUG] Active booking {Booking.Id}: ExpectedEnd={Booking.ExpectedEndTime}, UtcNow={DateTime.UtcNow}, Remaining={remaining}, Hours={Booking.Hours}");
            return remaining > TimeSpan.Zero ? remaining : TimeSpan.Zero;
        }

        /// <summary>
        /// Maps the computed DisplayStatus label to its badge color.
        /// Raw Booking.Status strings are intentionally not used here.
        /// </summary>
        private static Color GetDisplayStatusColor(string displayStatus)
        {
            return displayStatus switch
            {
                "Ongoing"       => Color.FromArgb("#F59E0B"),  // amber  — waiting to start
                "Active"        => Color.FromArgb("#22C55E"),  // green  — timer running
                "Paused"        => Color.FromArgb("#F59E0B"),  // amber  — timer paused
                "Time Finished" => Color.FromArgb("#EF4444"),  // red    — countdown hit zero
                "Completed"     => Color.FromArgb("#3B82F6"),  // blue   — admin completed
                "Cancelled"     => Color.FromArgb("#6B7280"),  // gray   — cancelled
                _               => Color.FromArgb("#6B7280")
            };
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        protected void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
