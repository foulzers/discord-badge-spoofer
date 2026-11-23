using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace FoulzDiscordBadgeSpoofer.Interface.Graphics.Elements;

public sealed class PercentConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is not double number) return 0d;
        return Math.Clamp(number / 100.0, 0, 1);
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is not double number) return 0d;
        return number * 100.0;
    }
}

public sealed class BooleanToVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        => value is bool flag && flag ? System.Windows.Visibility.Visible : System.Windows.Visibility.Collapsed;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => value is System.Windows.Visibility visible && visible == System.Windows.Visibility.Visible;
}

public sealed class InverseBoolConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        => value is not bool flag || !flag;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => value is not bool flag || !flag;
}

public sealed class ScaleConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is not double number) return 0d;
        var factor = 1d;
        if (parameter is not null && double.TryParse(parameter.ToString(), out var parsed)) factor = parsed;
        return number * factor;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is not double number) return 0d;
        var factor = 1d;
        if (parameter is not null && double.TryParse(parameter.ToString(), out var parsed)) factor = parsed;
        return factor == 0 ? 0 : number / factor;
    }
}

public sealed class ProgressWidthConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is not double number) return 0d;
        var width = 100d;
        if (parameter is not null &&
            double.TryParse(parameter.ToString(), NumberStyles.Any, CultureInfo.InvariantCulture, out var parsed))
            width = parsed;
        return Math.Clamp(number, 0, 100) / 100.0 * width;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => DependencyProperty.UnsetValue;
}
