using System.Globalization;

namespace ReBook.Maui.Converters;

/// <summary>
/// Returns true when the string value is null or empty (for showing fallback icon),
/// false when it has a value (for hiding the icon because an image is shown).
/// </summary>
public class StringNullOrEmptyConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return string.IsNullOrWhiteSpace(value as string);
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}
