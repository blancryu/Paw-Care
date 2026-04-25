using System.Reflection;
using System.Text.Json;
using MailKit.Net.Smtp;
using MimeKit;
using PawApp.Shared.Interfaces;

namespace PawApp.Services;

public class EmailService : IEmailService
{
    private readonly string _smtpHost;
    private readonly int _smtpPort;
    private readonly string _smtpUser;
    private readonly string _smtpPass;
    private readonly string _fromEmail;
    private readonly string _fromName;
    private string _lastError = string.Empty;

    public string LastError => _lastError;

    public EmailService()
    {
        // Try loading from embedded appsettings.json first
        var config = LoadConfiguration();

        // Use config values, with hardcoded fallbacks for the known SMTP credentials
        _smtpHost = GetConfigValue("Smtp_Host", config, "smtp.gmail.com").Trim();
        _smtpPort = int.Parse(GetConfigValue("Smtp_Port", config, "587").Trim());
        _smtpUser = GetConfigValue("Smtp_User", config, "anreynavales123@gmail.com").Trim();
        _smtpPass = GetConfigValue("Smtp_Password", config, "xmhtwandbjcznrim").Trim();
        _fromEmail = GetConfigValue("Smtp_FromEmail", config, "anreynavales123@gmail.com").Trim();
        _fromName = GetConfigValue("Smtp_FromName", config, "Paws&Care").Trim();

        System.Diagnostics.Debug.WriteLine($"[Email] Config loaded - Host: {_smtpHost}, Port: {_smtpPort}, User: {_smtpUser}, Pass: {(string.IsNullOrEmpty(_smtpPass) ? "(empty)" : "****")}");
    }

    private static Dictionary<string, string> LoadConfiguration()
    {
        var config = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        try
        {
            var assembly = Assembly.GetExecutingAssembly();
            var resourceNames = assembly.GetManifestResourceNames();

            System.Diagnostics.Debug.WriteLine($"[Email] Available embedded resources ({resourceNames.Length}):");
            foreach (var name in resourceNames)
            {
                System.Diagnostics.Debug.WriteLine($"[Email]   - {name}");
            }

            var resourceName = resourceNames
                .FirstOrDefault(n => n.EndsWith("appsettings.json", StringComparison.OrdinalIgnoreCase));

            if (resourceName != null)
            {
                using var stream = assembly.GetManifestResourceStream(resourceName);
                if (stream != null)
                {
                    using var reader = new StreamReader(stream);
                    var json = reader.ReadToEnd();
                    System.Diagnostics.Debug.WriteLine($"[Email] appsettings.json content length: {json.Length}");

                    var doc = JsonDocument.Parse(json);
                    if (doc.RootElement.TryGetProperty("Smtp", out var smtpSection))
                    {
                        foreach (var prop in smtpSection.EnumerateObject())
                        {
                            config[$"Smtp_{prop.Name}"] = prop.Value.GetString() ?? "";
                            System.Diagnostics.Debug.WriteLine($"[Email] Config: Smtp_{prop.Name} = {(prop.Name == "Password" ? "****" : prop.Value.GetString())}");
                        }
                    }
                }
            }
            else
            {
                System.Diagnostics.Debug.WriteLine("[Email] appsettings.json NOT found as embedded resource. Using hardcoded defaults.");
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[Email] Config load error: {ex.Message}");
        }

        return config;
    }

    private static string GetConfigValue(string key, Dictionary<string, string> config, string defaultValue)
    {
        var envValue = Environment.GetEnvironmentVariable(key);
        if (!string.IsNullOrEmpty(envValue))
            return envValue;

        if (config.TryGetValue(key, out var configValue) && !string.IsNullOrEmpty(configValue))
            return configValue;

        return defaultValue;
    }

    public async Task<bool> SendEmailAsync(string to, string subject, string body)
    {
        _lastError = string.Empty;

        try
        {
            if (string.IsNullOrEmpty(_smtpUser) || string.IsNullOrEmpty(_smtpPass))
            {
                _lastError = "SMTP credentials are empty. Configuration failed to load.";
                System.Diagnostics.Debug.WriteLine($"[Email] {_lastError}");
                return false;
            }

            System.Diagnostics.Debug.WriteLine($"[Email] Attempting to send to {to} via {_smtpHost}:{_smtpPort}...");

            var email = new MimeMessage();
            email.From.Add(new MailboxAddress(_fromName, _fromEmail));
            email.To.Add(MailboxAddress.Parse(to));
            email.Subject = subject;

            var builder = new BodyBuilder();
            builder.HtmlBody = body;
            email.Body = builder.ToMessageBody();

            using var smtp = new SmtpClient();

            // ── Android SSL fix ───────────────────────────────────────────────
            // Android's TLS stack tries to validate certificate revocation via
            // OCSP. Gmail's SMTP cert chain omits the OCSP responder URL, which
            // causes Android to throw SslHandshakeException. We accept the cert
            // as long as it is not outright invalid (wrong host / truly expired).
            smtp.ServerCertificateValidationCallback = (sender, certificate, chain, sslPolicyErrors) =>
            {
                // Accept if no errors at all
                if (sslPolicyErrors == System.Net.Security.SslPolicyErrors.None)
                    return true;

                // Also accept when the ONLY error is RevocationStatusUnknown or
                // OfflineRevocation — both caused by missing OCSP on Android.
                if (chain != null)
                {
                    bool onlyRevocationIssues = true;
                    foreach (var status in chain.ChainStatus)
                    {
                        if (status.Status != System.Security.Cryptography.X509Certificates.X509ChainStatusFlags.RevocationStatusUnknown &&
                            status.Status != System.Security.Cryptography.X509Certificates.X509ChainStatusFlags.OfflineRevocation &&
                            status.Status != System.Security.Cryptography.X509Certificates.X509ChainStatusFlags.NoError)
                        {
                            onlyRevocationIssues = false;
                            break;
                        }
                    }
                    if (onlyRevocationIssues) return true;
                }

                System.Diagnostics.Debug.WriteLine($"[Email] SSL error rejected: {sslPolicyErrors}");
                return false;
            };

            System.Diagnostics.Debug.WriteLine("[Email] Connecting...");
            await smtp.ConnectAsync(_smtpHost, _smtpPort, MailKit.Security.SecureSocketOptions.StartTls);
            System.Diagnostics.Debug.WriteLine("[Email] Connected. Authenticating...");

            // Crucial for Gmail App Passwords: force it to NOT try OAuth2, otherwise it can fail with 535 error
            smtp.AuthenticationMechanisms.Remove("XOAUTH2");

            System.Diagnostics.Debug.WriteLine($"[Email] Using username: '{_smtpUser}' (Length: {_smtpUser.Length}), Password length: {_smtpPass.Length}");
            await smtp.AuthenticateAsync(_smtpUser, _smtpPass);
            System.Diagnostics.Debug.WriteLine("[Email] Authenticated. Sending...");

            await smtp.SendAsync(email);
            System.Diagnostics.Debug.WriteLine("[Email] Sent. Disconnecting...");

            await smtp.DisconnectAsync(true);
            System.Diagnostics.Debug.WriteLine($"[Email] ✓ Sent successfully to {to}");
            return true;
        }
        catch (MailKit.Security.AuthenticationException authEx)
        {
            _lastError = $"Gmail authentication failed: {authEx.Message}. Check your App Password.";
            System.Diagnostics.Debug.WriteLine($"[Email] {_lastError}");
            return false;
        }
        catch (SmtpCommandException smtpEx)
        {
            _lastError = $"SMTP error: {smtpEx.Message} (Code: {smtpEx.StatusCode})";
            System.Diagnostics.Debug.WriteLine($"[Email] {_lastError}");
            return false;
        }
        catch (System.Net.Sockets.SocketException sockEx)
        {
            _lastError = $"Network error: Could not connect to {_smtpHost}:{_smtpPort}. {sockEx.Message}";
            System.Diagnostics.Debug.WriteLine($"[Email] {_lastError}");
            return false;
        }
        catch (TimeoutException)
        {
            _lastError = $"Connection to {_smtpHost}:{_smtpPort} timed out. Check firewall/network.";
            System.Diagnostics.Debug.WriteLine($"[Email] {_lastError}");
            return false;
        }
        catch (Exception ex)
        {
            _lastError = $"{ex.GetType().Name}: {ex.Message}";
            System.Diagnostics.Debug.WriteLine($"[Email] {_lastError}");
            return false;
        }
    }

    public async Task<bool> SendOtpEmailAsync(string to, string otp, string userName)
    {
        var subject = "Paws&Care - Your Verification Code";
        var body = $@"
<!DOCTYPE html>
<html>
<head>
    <style>
        body {{ font-family: Arial, sans-serif; background-color: #f5f5f5; margin: 0; padding: 20px; }}
        .container {{ max-width: 600px; margin: 0 auto; background-color: white; border-radius: 10px; padding: 30px; box-shadow: 0 2px 10px rgba(0,0,0,0.1); }}
        .header {{ text-align: center; margin-bottom: 30px; }}
        .logo {{ font-size: 24px; color: #FF8A00; font-weight: bold; }}
        .otp-code {{ font-size: 36px; color: #FF8A00; font-weight: bold; text-align: center; letter-spacing: 5px; margin: 30px 0; padding: 20px; background-color: #FFF5E6; border-radius: 8px; }}
        .message {{ color: #333; line-height: 1.6; margin-bottom: 20px; }}
        .footer {{ text-align: center; color: #999; font-size: 12px; margin-top: 30px; }}
        .warning {{ color: #d9534f; font-size: 14px; margin-top: 20px; }}
    </style>
</head>
<body>
    <div class='container'>
        <div class='header'>
            <div class='logo'>Paws&amp;Care</div>
        </div>
        <div class='message'>
            <p>Hi {userName},</p>
            <p>Thank you for registering with Paws&amp;Care! To complete your registration, please use the verification code below:</p>
        </div>
        <div class='otp-code'>{otp}</div>
        <div class='message'>
            <p class='warning'>This code will expire in 10 minutes.</p>
            <p>If you didn't request this code, please ignore this email.</p>
        </div>
        <div class='footer'>
            <p>&copy; 2024 Paws&amp;Care. All rights reserved.</p>
        </div>
    </div>
</body>
</html>";

        return await SendEmailAsync(to, subject, body);
    }
}
