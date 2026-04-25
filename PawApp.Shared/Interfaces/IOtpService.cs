namespace PawApp.Shared.Interfaces;

public interface IOtpService
{
    string GenerateOtp();
    void StoreOtp(string email, string otp);
    bool VerifyOtp(string email, string otp);
    void RemoveOtp(string email);
    bool CanSendOtp(string email);
    DateTime? GetRemainingTime(string email);
    int GetRemainingSeconds(string email);
}
