namespace KompasParser.Models;

/// <summary>
/// Категория операции дерева построения. Используется для фильтрации
/// и подбора иконки в UI.
/// </summary>
public enum OperationKind
{
    /// <summary>Неизвестная или неподдерживаемая операция.</summary>
    Unknown,

    /// <summary>Эскиз.</summary>
    Sketch,

    /// <summary>Операция выдавливания (boss extrude).</summary>
    Extrude,

    /// <summary>Вырез выдавливанием.</summary>
    CutExtrude,

    /// <summary>Операция вращения.</summary>
    Revolve,

    /// <summary>Вырез вращением.</summary>
    CutRevolve,

    /// <summary>Кинематическая операция (sweep) / по сечениям.</summary>
    Loft,

    /// <summary>Кинематическая операция по траектории.</summary>
    Sweep,

    /// <summary>Скругление.</summary>
    Fillet,

    /// <summary>Фаска.</summary>
    Chamfer,

    /// <summary>Отверстие (простое или сложное).</summary>
    Hole,

    /// <summary>Оболочка.</summary>
    Shell,

    /// <summary>Уклон.</summary>
    Draft,

    /// <summary>Ребро жёсткости.</summary>
    Rib,

    /// <summary>Резьба.</summary>
    Thread,

    /// <summary>Плоскость / вспомогательная геометрия.</summary>
    Plane,

    /// <summary>Ось.</summary>
    Axis,

    /// <summary>Точка.</summary>
    Point,

    /// <summary>Зеркальное отражение элементов.</summary>
    Mirror,

    /// <summary>Массив (линейный / круговой / по точкам).</summary>
    Pattern,

    /// <summary>Сборочный компонент (для сборок).</summary>
    Component,

    /// <summary>Системный/сервисный элемент (например, корневой элемент).</summary>
    Root,

    /// <summary>Условное обозначение / косметика.</summary>
    Cosmetic,
}
