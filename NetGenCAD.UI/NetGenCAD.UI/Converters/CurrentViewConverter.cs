using System;
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Data.Converters;

namespace NetGenCAD.UI.Converters;

public class CurrentViewConverter : IValueConverter
{
    public bool Invert { get; set; }

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (parameter is not Type viewType || !typeof(Control).IsAssignableFrom(viewType))
            return AvaloniaProperty.UnsetValue;

        if (value is not null && value is not Control)
            return AvaloniaProperty.UnsetValue;

        return viewType.IsInstanceOfType(value) != Invert;
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException("Current view comparisons cannot be converted back to views.");
}
