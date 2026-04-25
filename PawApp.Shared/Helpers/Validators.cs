using System.Text.RegularExpressions;

namespace PawApp.Shared.Helpers;

public static class Validators
{
    public static bool CheckRequired(string value)
    {
        return !string.IsNullOrWhiteSpace(value);
    }

    public static bool IsValidEmail(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return false;
        }

        return Regex.IsMatch(email, @"^[^\s@]+@[^\s@]+\.[^\s@]+$", RegexOptions.IgnoreCase);
    }

    public static bool PasswordsMatch(string password, string confirmPassword)
    {
        return string.Equals(password, confirmPassword);
    }
}
