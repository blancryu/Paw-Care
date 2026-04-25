using System.Globalization;

namespace PawApp.Converters;

public class RequestTypeTextConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return value?.ToString() switch
        {
            "Extension" => "Extension",
            _ => "New Stay" // Default for NewStay or null
        };
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}
