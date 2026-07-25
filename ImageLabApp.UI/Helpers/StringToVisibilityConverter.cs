using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace ImageLabApp.UI.Helpers;

/// <summary>Colapsa el elemento cuando la cadena está vacía.</summary>
public sealed class StringToVisibilityConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => string.IsNullOrWhiteSpace(value as string) ? Visibility.Collapsed : Visibility.Visible;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
