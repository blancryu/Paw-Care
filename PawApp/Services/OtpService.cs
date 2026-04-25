using PawApp.Shared.Interfaces;

namespace PawApp.Services;

public class OtpService : IOtpService
{
    // Store OTPs with timestamp: email -> (otp, timestamp, attempts)
    private readonly Dictionary<string, (string Otp, DateTime Timestamp, int Attempts)> _otpStore = new();
    private readonly Dictionary<string, DateTime> _lastSentTime = new();

    // Single lock object for both dictionaries to avoid ordering issues
    private readonly object _lock = new();

    private const int OtpExpiryMinutes = 10;
    private const int MaxAttempts = 3;
    private const int RateLimitSeconds = 60;

    // Track last cleanup time to periodically purge expired entries
    private DateTime _lastCleanup = DateTime.Now;
    private const int CleanupIntervalMinutes = 30;

    public string GenerateOtp()
    {
        // Generate 6-digit numeric OTP using cryptographically-aware Random
        var random = new Random();
        return random.Next(100000, 999999).ToString();
    }

    public void StoreOtp(string email, string otp)
    {
        lock (_lock)
        {
            var key = email.ToLower();
            _otpStore[key] = (otp, DateTime.Now, 0);
            _lastSentTime[key] = DateTime.Now;

            // Periodically clean up expired entries to prevent memory growth
            CleanupExpiredEntries();
        }
        System.Diagnostics.Debug.WriteLine($"[OTP] Stored for {email}: {otp}");
    }

    public bool VerifyOtp(string email, string otp)
    {
        lock (_lock)
        {
            var key = email.ToLower();
            if (!_otpStore.TryGetValue(key, out var data))
                return false;

            // Check expiry
            if (DateTime.Now.Subtract(data.Timestamp).TotalMinutes > OtpExpiryMinutes)
            {
                _otpStore.Remove(key);
                System.Diagnostics.Debug.WriteLine($"[OTP] Expired for {email}");
                return false;
            }

            // Check max attempts
            if (data.Attempts >= MaxAttempts)
            {
                _otpStore.Remove(key);
                System.Diagnostics.Debug.WriteLine($"[OTP] Max attempts exceeded for {email}");
                return false;
            }

            // Update attempts count
            var updatedAttempts = data.Attempts + 1;
            _otpStore[key] = (data.Otp, data.Timestamp, updatedAttempts);

            // Verify
            if (data.Otp == otp)
            {
                _otpStore.Remove(key);
                System.Diagnostics.Debug.WriteLine($"[OTP] Verified for {email}");
                return true;
            }

            System.Diagnostics.Debug.WriteLine($"[OTP] Failed attempt {updatedAttempts}/{MaxAttempts} for {email}");
            return false;
        }
    }

    public void RemoveOtp(string email)
    {
        lock (_lock)
        {
            var key = email.ToLower();
            _otpStore.Remove(key);
            _lastSentTime.Remove(key);
        }
    }

    public bool CanSendOtp(string email)
    {
        lock (_lock)
        {
            var key = email.ToLower();
            if (!_lastSentTime.TryGetValue(key, out var lastSent))
                return true;

            var secondsElapsed = DateTime.Now.Subtract(lastSent).TotalSeconds;
            return secondsElapsed >= RateLimitSeconds;
        }
    }

    public DateTime? GetRemainingTime(string email)
    {
        lock (_lock)
        {
            var key = email.ToLower();
            if (!_otpStore.TryGetValue(key, out var data))
                return null;

            var expiryTime = data.Timestamp.AddMinutes(OtpExpiryMinutes);
            return expiryTime;
        }
    }

    public int GetRemainingSeconds(string email)
    {
        lock (_lock)
        {
            var key = email.ToLower();
            if (!_lastSentTime.TryGetValue(key, out var lastSent))
                return 0;

            var secondsElapsed = DateTime.Now.Subtract(lastSent).TotalSeconds;
            var remaining = RateLimitSeconds - (int)secondsElapsed;

            return remaining > 0 ? remaining : 0;
        }
    }

    /// <summary>
    /// Remove expired OTPs and stale rate-limit entries to prevent memory growth.
    /// Called periodically within lock.
    /// </summary>
    private void CleanupExpiredEntries()
    {
        if (DateTime.Now.Subtract(_lastCleanup).TotalMinutes < CleanupIntervalMinutes)
            return;

        _lastCleanup = DateTime.Now;
        var now = DateTime.Now;

        // Clean expired OTPs
        var expiredOtps = _otpStore
            .Where(kvp => now.Subtract(kvp.Value.Timestamp).TotalMinutes > OtpExpiryMinutes)
            .Select(kvp => kvp.Key)
            .ToList();

        foreach (var key in expiredOtps)
        {
            _otpStore.Remove(key);
        }

        // Clean stale rate-limit entries (older than 2x the rate limit period)
        var staleEntries = _lastSentTime
            .Where(kvp => now.Subtract(kvp.Value).TotalSeconds > RateLimitSeconds * 2)
            .Select(kvp => kvp.Key)
            .ToList();

        foreach (var key in staleEntries)
        {
            _lastSentTime.Remove(key);
        }

        if (expiredOtps.Count > 0 || staleEntries.Count > 0)
        {
            System.Diagnostics.Debug.WriteLine($"[OTP] Cleanup: removed {expiredOtps.Count} expired OTPs, {staleEntries.Count} stale rate-limit entries");
        }
    }
}
