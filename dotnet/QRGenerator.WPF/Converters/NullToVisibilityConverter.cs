using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace QRGenerator.WPF.Converters;

/// <summary>
/// Converts null values to Visibility (Collapsed for non-null, Visible for null)
/// </summary>
public class NullToVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        return value == null ? Visibility.Visible : Visibility.Collapsed;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}
