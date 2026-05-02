using System.Globalization;
using System.Windows.Data;

namespace KompasParser.UI.Converters;

/// <summary>Подавлен ⇒ opacity 0.45, иначе 1.</summary>
public sealed class SuppressedToOpacityConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is bool b && b ? 0.45 : 1.0;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
