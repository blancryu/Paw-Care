namespace PawApp.Shared.Interfaces;

public interface IEmailService
{
    Task<bool> SendEmailAsync(string to, string subject, string body);
    Task<bool> SendOtpEmailAsync(string to, string otp, string userName);
}
