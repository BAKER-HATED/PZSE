using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace PZSE.Client.Converters;

public sealed class BoolToVisibilityConverter : IValueConverter
{
    public bool Invert { get; set; }

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        bool flag = value switch
        {
            bool b => b,
            int i => i != 0,
            string s => !string.IsNullOrEmpty(s),
            null => false,
            _ => true
        };
        bool invert = Invert || (parameter is string p && p.Equals("Invert", StringComparison.OrdinalIgnoreCase));
        if (invert) flag = !flag;
        return flag ? Visibility.Visible : Visibility.Collapsed;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

public sealed class InvertBoolConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is bool b ? !b : true;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is bool b ? !b : false;
}

public sealed class HexOffsetConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is int offset) return $"0x{offset:x4}";
        return string.Empty;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

public sealed class TraceValueFormatterConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return value switch
        {
            null => string.Empty,
            bool b => $" = {(b ? "true" : "false")}",
            float f => $" = {(Math.Abs(f - Math.Truncate(f)) < 1e-6 ? Math.Truncate(f).ToString(CultureInfo.InvariantCulture) : f.ToString("F4", CultureInfo.InvariantCulture))}",
            double d => $" = {(Math.Abs(d - Math.Truncate(d)) < 1e-9 ? Math.Truncate(d).ToString(CultureInfo.InvariantCulture) : d.ToString("F4", CultureInfo.InvariantCulture))}",
            string s => $" = {(s.Length == 0 ? "\"\"" : $"\"{(s.Length > 60 ? s[..60] + "..." : s)}\"")}",
            _ => $" = {value}"
        };
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
