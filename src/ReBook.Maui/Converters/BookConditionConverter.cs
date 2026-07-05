using System.Globalization;
using ReBook.Shared;

namespace ReBook.Maui.Converters;

public class BookConditionConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is BookCondition condition)
        {
            return condition switch
            {
                BookCondition.New100 => "Mới 100%",
                BookCondition.New90 => "Mới 90%",
                BookCondition.Old => "Cũ",
                _ => "Cũ"
            };
        }
        return string.Empty;
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}