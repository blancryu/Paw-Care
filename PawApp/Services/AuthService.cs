using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using PawApp.Shared;
using PawApp.Shared.Interfaces;
using PawApp.Shared.Models;

namespace PawApp.Services;

public class AuthService : IAuthService
{
    private readonly HttpClient _httpClient;
    private readonly FirebaseContext _firebaseContext;
    private User? _currentUser;

    public AuthService(FirebaseContext firebaseContext)
    {
        _httpClient = new HttpClient();
        _firebaseContext = firebaseContext;
    }

    // ── Register ─────────────────────────────────────────────────────────────

    public async Task<bool> RegisterAsync(User user, string password)
    {
        try
        {
            var payload = new { email = user.Email, password, returnSecureToken = true };
            var json    = JsonSerializer.Serialize(payload);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            var response = await _httpClient.PostAsync(
                $"https://identitytoolkit.googleapis.com/v1/accounts:signUp?key={FirebaseConfig.ApiKey}",
                content);

            if (!response.IsSuccessStatusCode) return false;

            var result = JsonSerializer.Deserialize<FirebaseAuthResponse>(
                await response.Content.ReadAsStringAsync());

            if (result?.LocalId == null) return false;

            user.Id = result.LocalId;

            // Write base profile to Firestore (id, fullName, email, role only)
            var fields = new Dictionary<string, object?>
            {
                ["id"]       = user.Id,
                ["fullName"] = user.FullName,
                ["email"]    = user.Email,
                ["role"]     = user.Role ?? "User"
            };

            var fsBody    = JsonSerializer.Serialize(FirestoreHelper.ToFirestoreFields(fields));
            var fsContent = new StringContent(fsBody, Encoding.UTF8, "application/json");
            var fsRequest = new HttpRequestMessage(HttpMethod.Patch,
                $"{FirebaseConfig.FirestoreBaseUrl}/users/{user.Id}");
            fsRequest.Headers.Authorization =
                new AuthenticationHeaderValue("Bearer", result.IdToken);
            fsRequest.Content = fsContent;

            await _httpClient.SendAsync(fsRequest);
            return true;
        }
        catch { return false; }
    }

    // ── Login (kept lightweight — does NOT load extended profile fields) ──────

    public async Task<bool> LoginAsync(string email, string password)
    {
        try
        {
            var payload = new { email, password, returnSecureToken = true };
            var json    = JsonSerializer.Serialize(payload);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            var response = await _httpClient.PostAsync(
                $"https://identitytoolkit.googleapis.com/v1/accounts:signInWithPassword?key={FirebaseConfig.ApiKey}",
                content);

            if (!response.IsSuccessStatusCode) return false;

            var result = JsonSerializer.Deserialize<FirebaseAuthResponse>(
                await response.Content.ReadAsStringAsync());

            if (result?.LocalId == null || result.IdToken == null) return false;

            _firebaseContext.IdToken = result.IdToken;
            _firebaseContext.UserId  = result.LocalId;
            _currentUser             = null;

            // Fetch ONLY base fields for fast login
            var profileReq = new HttpRequestMessage(HttpMethod.Get,
                $"{FirebaseConfig.FirestoreBaseUrl}/users/{result.LocalId}");
            profileReq.Headers.Authorization =
                new AuthenticationHeaderValue("Bearer", result.IdToken);

            var profileRes = await _httpClient.SendAsync(profileReq);

            if (profileRes.IsSuccessStatusCode)
            {
                var doc = JsonDocument.Parse(await profileRes.Content.ReadAsStringAsync());
                if (doc.RootElement.TryGetProperty("fields", out var f))
                {
                    _currentUser = new User
                    {
                        Id       = FirestoreHelper.GetString(f, "id"),
                        FullName = FirestoreHelper.GetString(f, "fullName"),
                        Email    = FirestoreHelper.GetString(f, "email"),
                        Role     = FirestoreHelper.GetString(f, "role") ?? "User"
                    };
                }
            }

            _currentUser ??= new User { Id = result.LocalId, Email = email, Role = "User" };
            return true;
        }
        catch { return false; }
    }

    // ── Get current cached user ───────────────────────────────────────────────

    public Task<User?> GetCurrentUserAsync() => Task.FromResult(_currentUser);

    // ── Get user by ID (base fields) ─────────────────────────────────────────

    public async Task<User?> GetUserByIdAsync(string userId)
    {
        try
        {
            var request = new HttpRequestMessage(HttpMethod.Get,
                $"{FirebaseConfig.FirestoreBaseUrl}/users/{userId}");
            request.Headers.Authorization =
                new AuthenticationHeaderValue("Bearer", _firebaseContext.IdToken);

            var response = await _httpClient.SendAsync(request);
            if (!response.IsSuccessStatusCode) return null;

            var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            if (doc.RootElement.TryGetProperty("fields", out var f))
            {
                return new User
                {
                    Id       = FirestoreHelper.GetString(f, "id"),
                    FullName = FirestoreHelper.GetString(f, "fullName"),
                    Email    = FirestoreHelper.GetString(f, "email"),
                    Role     = FirestoreHelper.GetString(f, "role") ?? "User"
                };
            }
            return null;
        }
        catch { return null; }
    }

    // ── Get FULL profile (all 8 fields) — called from ProfilePage ────────────

    public async Task<User?> GetFullProfileAsync(string userId)
    {
        try
        {
            var request = new HttpRequestMessage(HttpMethod.Get,
                $"{FirebaseConfig.FirestoreBaseUrl}/users/{userId}");
            request.Headers.Authorization =
                new AuthenticationHeaderValue("Bearer", _firebaseContext.IdToken);

            var response = await _httpClient.SendAsync(request);
            if (!response.IsSuccessStatusCode) return null;

            var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            if (doc.RootElement.TryGetProperty("fields", out var f))
            {
                return new User
                {
                    Id                     = FirestoreHelper.GetString(f, "id"),
                    FullName               = FirestoreHelper.GetString(f, "fullName"),
                    Email                  = FirestoreHelper.GetString(f, "email"),
                    Role                   = FirestoreHelper.GetString(f, "role") ?? "User",
                    Phone                  = FirestoreHelper.GetString(f, "phone"),
                    Address                = FirestoreHelper.GetString(f, "address"),
                    EmergencyContactName   = FirestoreHelper.GetString(f, "emergencyContactName"),
                    EmergencyContactNumber = FirestoreHelper.GetString(f, "emergencyContactNumber"),
                };
            }
            return null;
        }
        catch { return null; }
    }

    // ── Update editable profile fields only (preserves id, email, role) ──────

    public async Task<bool> UpdateUserProfileAsync(User user)
    {
        try
        {
            // Send the entire profile object. Omitting updateMask overwrites the document with these exact fields.
            var fields = new Dictionary<string, object?>
            {
                ["id"]                     = user.Id,
                ["email"]                  = user.Email,
                ["role"]                   = user.Role ?? "User",
                ["fullName"]               = user.FullName ?? "",
                ["phone"]                  = user.Phone ?? "",
                ["address"]                = user.Address ?? "",
                ["emergencyContactName"]   = user.EmergencyContactName ?? "",
                ["emergencyContactNumber"] = user.EmergencyContactNumber ?? "",
            };

            var fsBody    = JsonSerializer.Serialize(FirestoreHelper.ToFirestoreFields(fields));
            var fsContent = new StringContent(fsBody, Encoding.UTF8, "application/json");
            
            // Raw Patch without update mask safely updates all included fields.
            var request   = new HttpRequestMessage(HttpMethod.Patch,
                $"{FirebaseConfig.FirestoreBaseUrl}/users/{user.Id}");
            
            request.Headers.Authorization =
                new AuthenticationHeaderValue("Bearer", _firebaseContext.IdToken);
            request.Content = fsContent;

            var response = await _httpClient.SendAsync(request);

            if (response.IsSuccessStatusCode)
            {
                // Sync in-memory cache
                if (_currentUser != null)
                {
                    _currentUser.FullName               = user.FullName;
                    _currentUser.Phone                  = user.Phone;
                    _currentUser.Address                = user.Address;
                    _currentUser.EmergencyContactName   = user.EmergencyContactName;
                    _currentUser.EmergencyContactNumber = user.EmergencyContactNumber;
                }
                return true;
            }
            return false;
        }
        catch { return false; }
    }

    // ── Change password (re-auth → update) ───────────────────────────────────

    public async Task<bool> ChangePasswordAsync(string email, string currentPassword, string newPassword)
    {
        try
        {
            // Step 1: Re-authenticate to verify current password
            var verifyPayload = new { email, password = currentPassword, returnSecureToken = true };
            var verifyContent = new StringContent(
                JsonSerializer.Serialize(verifyPayload), Encoding.UTF8, "application/json");

            var verifyResponse = await _httpClient.PostAsync(
                $"https://identitytoolkit.googleapis.com/v1/accounts:signInWithPassword?key={FirebaseConfig.ApiKey}",
                verifyContent);

            if (!verifyResponse.IsSuccessStatusCode) return false;

            var verifyResult = JsonSerializer.Deserialize<FirebaseAuthResponse>(
                await verifyResponse.Content.ReadAsStringAsync());

            if (verifyResult?.IdToken == null) return false;

            // Step 2: Update password using the freshly-obtained token
            var updatePayload = new
            {
                idToken          = verifyResult.IdToken,
                password         = newPassword,
                returnSecureToken = true
            };
            var updateContent = new StringContent(
                JsonSerializer.Serialize(updatePayload), Encoding.UTF8, "application/json");

            var updateResponse = await _httpClient.PostAsync(
                $"https://identitytoolkit.googleapis.com/v1/accounts:update?key={FirebaseConfig.ApiKey}",
                updateContent);

            if (!updateResponse.IsSuccessStatusCode) return false;

            // Refresh the stored token with the new one so the session stays valid
            var updateResult = JsonSerializer.Deserialize<FirebaseAuthResponse>(
                await updateResponse.Content.ReadAsStringAsync());

            if (updateResult?.IdToken != null)
                _firebaseContext.IdToken = updateResult.IdToken;

            return true;
        }
        catch { return false; }
    }

    // ── Logout ────────────────────────────────────────────────────────────────

    public Task LogoutAsync()
    {
        _currentUser             = null;
        _firebaseContext.IdToken = null;
        _firebaseContext.UserId  = null;
        return Task.CompletedTask;
    }

    // ── Password Reset ────────────────────────────────────────────────────────

    public async Task<bool> SendPasswordResetEmailAsync(string email)
    {
        try
        {
            var payload = new { requestType = "PASSWORD_RESET", email };
            var json    = JsonSerializer.Serialize(payload);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            var response = await _httpClient.PostAsync(
                $"https://identitytoolkit.googleapis.com/v1/accounts:sendOobCode?key={FirebaseConfig.ApiKey}",
                content);

            // Log the actual Firebase error so we can debug it
            if (!response.IsSuccessStatusCode)
            {
                var errorBody = await response.Content.ReadAsStringAsync();
                System.Diagnostics.Debug.WriteLine($"[ForgotPassword] Firebase error {(int)response.StatusCode}: {errorBody}");
            }

            return response.IsSuccessStatusCode;
        }
        catch (Exception ex)
        { 
            System.Diagnostics.Debug.WriteLine($"[ForgotPassword] Exception: {ex.Message}");
            return false; 
        }
    }
}

// ── Firebase REST response DTO ────────────────────────────────────────────────

public class FirebaseAuthResponse
{
    [System.Text.Json.Serialization.JsonPropertyName("localId")]
    public string? LocalId { get; set; }

    [System.Text.Json.Serialization.JsonPropertyName("idToken")]
    public string? IdToken { get; set; }
}
