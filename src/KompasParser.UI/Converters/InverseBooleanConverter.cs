using System.Globalization;
using System.Windows.Data;

namespace KompasParser.UI.Converters;

/// <summary>Инвертирует bool. Нужен для биндинга «IsBusy → IsEnabled = !IsBusy».</summary>
public sealed class InverseBooleanConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is bool b ? !b : false;

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is bool b ? !b : false;
}
