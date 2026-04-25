using System.Globalization;

namespace PawApp.Converters;

/// <summary>
/// Returns true when the bound string value is non-null and non-empty.
/// Used to show optional fields (like Reason) only when they have content.
/// </summary>
public class IsNotNullOrEmptyConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return !string.IsNullOrWhiteSpace(value?.ToString());
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}
