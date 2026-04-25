using System.Globalization;

namespace PawApp.Converters;

public class RequestTypeColorConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return value?.ToString() switch
        {
            "Extension" => Colors.Orange,
            _ => Colors.Purple // Default for NewStay or null
        };
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}
