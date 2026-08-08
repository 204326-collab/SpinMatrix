using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace ImageLabApp.UI.Helpers;

public sealed class StringToVisibilityConverter : IValueConverter
{
    #region Metodos
    //******************************************************************
    //************************** begin region **************************
    //**************************** Metodos *****************************
    //******************************************************************

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => string.IsNullOrWhiteSpace(value as string) ? Visibility.Collapsed : Visibility.Visible;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();

    //******************************************************************
    //*************************** end region ***************************
    //******************************************************************
    #endregion
}

public sealed class InverseBooleanToVisibilityConverter : IValueConverter
{
    #region Metodos
    //******************************************************************
    //************************** begin region **************************
    //**************************** Metodos *****************************
    //******************************************************************

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is true ? Visibility.Collapsed : Visibility.Visible;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();

    //******************************************************************
    //*************************** end region ***************************
    //******************************************************************
    #endregion
}
