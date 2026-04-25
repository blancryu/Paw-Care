using PawApp.Shared.Models;

namespace PawApp.Shared.Interfaces;

public interface IAuthService
{
    Task<bool> LoginAsync(string email, string password);
    Task<bool> RegisterAsync(User user, string password);
    Task<User?> GetCurrentUserAsync();
    Task<User?> GetUserByIdAsync(string userId);

    /// <summary>Fetches all profile fields from Firestore. Called from ProfilePage, not LoginAsync.</summary>
    Task<User?> GetFullProfileAsync(string userId);

    /// <summary>Updates only editable profile fields in Firestore. Preserves id, email, role.</summary>
    Task<bool> UpdateUserProfileAsync(User user);

    /// <summary>Re-authenticates with currentPassword then sets newPassword via Firebase REST.</summary>
    Task<bool> ChangePasswordAsync(string email, string currentPassword, string newPassword);

    Task LogoutAsync();

    /// <summary>Sends a Firebase password reset email to the given address.</summary>
    Task<bool> SendPasswordResetEmailAsync(string email);
}
