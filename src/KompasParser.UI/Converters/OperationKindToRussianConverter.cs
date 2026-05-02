using System.Globalization;
using System.Windows.Data;
using KompasParser.Models;

namespace KompasParser.UI.Converters;

/// <summary>Подписи фильтра по типу операции на русском.</summary>
public sealed class OperationKindToRussianConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is null) return "Все типы";
        if (value is OperationKind k)
        {
            return k switch
            {
                OperationKind.Sketch => "Эскиз",
                OperationKind.Extrude => "Выдавливание",
                OperationKind.CutExtrude => "Вырез выдавливанием",
                OperationKind.Revolve => "Вращение",
                OperationKind.CutRevolve => "Вырез вращением",
                OperationKind.Loft => "По сечениям",
                OperationKind.Sweep => "Кинематически",
                OperationKind.Fillet => "Скругление",
                OperationKind.Chamfer => "Фаска",
                OperationKind.Hole => "Отверстие",
                OperationKind.Shell => "Оболочка",
                OperationKind.Draft => "Уклон",
                OperationKind.Rib => "Ребро жёсткости",
                OperationKind.Thread => "Резьба",
                OperationKind.Plane => "Плоскость",
                OperationKind.Axis => "Ось",
                OperationKind.Point => "Точка",
                OperationKind.Mirror => "Зеркало",
                OperationKind.Pattern => "Массив",
                OperationKind.Component => "Компонент сборки",
                OperationKind.Root => "Корень",
                OperationKind.Cosmetic => "Косметика",
                _ => "Неизвестно",
            };
        }
        return value.ToString() ?? string.Empty;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
