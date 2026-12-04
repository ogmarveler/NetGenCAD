using Avalonia.Data.Converters;
using System;
using System.Globalization;

namespace NetGenCAD.UI.Converters;

public class ThemeToIconConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is string theme)
        {
            // Return the icon key based on theme
            return theme.Contains("Light", StringComparison.OrdinalIgnoreCase)
                ? "weather_sunny_regular"  // Light theme icon
                : "weather_moon_regular";       // Dark theme icon
        }
        return null;
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}
