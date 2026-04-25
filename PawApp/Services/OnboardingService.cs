namespace PawApp.Services;

/// <summary>
/// Manages first-time onboarding state per user using MAUI Preferences.
/// Keys are scoped per userId so that each account on the same device is tracked independently.
/// </summary>
public class OnboardingService
{
    // Key: whether the full onboarding walkthrough has been completed (or skipped)
    private const string OnboardingCompletedKeyPrefix = "onboarding_completed_";

    // Key: whether the overtime precaution notice has been seen
    private const string OvertimeNoticeSeenKeyPrefix = "overtime_notice_seen_";

    /// <summary>
    /// Returns true if onboarding should be shown for this user (i.e. not yet completed).
    /// </summary>
    public bool ShouldShowOnboarding(string userId)
    {
        if (string.IsNullOrEmpty(userId)) return false;
        return !Preferences.Get(OnboardingCompletedKeyPrefix + userId, false);
    }

    /// <summary>
    /// Marks the onboarding walkthrough as completed for this user.
    /// </summary>
    public void MarkOnboardingCompleted(string userId)
    {
        if (string.IsNullOrEmpty(userId)) return;
        Preferences.Set(OnboardingCompletedKeyPrefix + userId, true);
    }

    /// <summary>
    /// Returns true if the overtime precaution notice has already been shown.
    /// </summary>
    public bool HasSeenOvertimeNotice(string userId)
    {
        if (string.IsNullOrEmpty(userId)) return false;
        return Preferences.Get(OvertimeNoticeSeenKeyPrefix + userId, false);
    }

    /// <summary>
    /// Marks the overtime precaution notice as seen for this user.
    /// </summary>
    public void MarkOvertimeNoticeSeen(string userId)
    {
        if (string.IsNullOrEmpty(userId)) return;
        Preferences.Set(OvertimeNoticeSeenKeyPrefix + userId, true);
    }
}
