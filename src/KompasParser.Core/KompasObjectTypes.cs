using KompasParser.Models;

namespace KompasParser.Core;

/// <summary>
/// Константы кодов типов объектов КОМПАС-3D API7 (значения из <c>ksObj3dTypeEnum</c>).
/// Используются для распознавания операций в дереве построения.
/// </summary>
/// <remarks>
/// Полный список доступен в SDK ASCON; здесь приведены только те значения,
/// которые реально нужны парсеру. Источник — файл констант ksObj3dTypeEnum
/// и open-source примеры.
/// </remarks>
public static class KompasObjectTypes
{
    // ==== Эскизы / вспомогательная геометрия ====
    public const int o3d_sketch                = 65;
    public const int o3d_planeOffset           = 21;
    public const int o3d_planeAngle            = 22;
    public const int o3d_plane3Points          = 23;
    public const int o3d_planeNormalToEdge     = 24;
    public const int o3d_planeTangentToFace    = 25;
    public const int o3d_planeNormalToSurface  = 26;
    public const int o3d_axis2Points           = 27;
    public const int o3d_axis2Planes           = 28;
    public const int o3d_axisEdge              = 29;
    public const int o3d_axisConeFace          = 30;
    public const int o3d_axisOperation         = 31;
    public const int o3d_pointByCoordinates    = 80;

    // ==== Основные операции ====
    public const int o3d_baseExtrusion         = 5;     // Операция выдавливания (первая)
    public const int o3d_bossExtrusion         = 39;    // Приклеить выдавливанием
    public const int o3d_cutExtrusion          = 40;    // Вырезать выдавливанием
    public const int o3d_baseRotated           = 6;     // Операция вращения (первая)
    public const int o3d_bossRotated           = 41;    // Приклеить вращением
    public const int o3d_cutRotated            = 42;    // Вырезать вращением
    public const int o3d_baseLofted            = 7;     // По сечениям (первая)
    public const int o3d_bossLofted            = 43;    // Приклеить по сечениям
    public const int o3d_cutLofted             = 44;    // Вырезать по сечениям
    public const int o3d_baseEvolution         = 8;     // Кинематическая операция (первая)
    public const int o3d_bossEvolution         = 45;    // Приклеить кинематически
    public const int o3d_cutEvolution          = 46;    // Вырезать кинематически

    public const int o3d_fillet                = 34;
    public const int o3d_chamfer               = 35;
    public const int o3d_hole                  = 38;
    public const int o3d_shellOperation        = 36;
    public const int o3d_thinWall              = 47;    // Тонкостенный
    public const int o3d_rib                   = 48;
    public const int o3d_draftOperation        = 49;
    public const int o3d_threadDescription     = 113;

    public const int o3d_mirrorOperation       = 50;
    public const int o3d_mirrorAllOperation    = 51;
    public const int o3d_circularCopy          = 53;
    public const int o3d_directionCopy         = 52;    // По сетке
    public const int o3d_curveCopy             = 54;
    public const int o3d_pointsCopy            = 55;

    public const int o3d_macroObject           = 67;    // Группа / контейнер
    public const int o3d_part                  = 1;     // Деталь
    public const int o3d_assembly              = 2;     // Сборка
    public const int o3d_assemblyComponent     = 75;    // Компонент сборки

    /// <summary>
    /// Преобразует «сырой» код типа из API в нормализованную категорию.
    /// </summary>
    public static OperationKind ToKind(int rawType) => rawType switch
    {
        o3d_sketch => OperationKind.Sketch,

        o3d_baseExtrusion or o3d_bossExtrusion => OperationKind.Extrude,
        o3d_cutExtrusion => OperationKind.CutExtrude,

        o3d_baseRotated or o3d_bossRotated => OperationKind.Revolve,
        o3d_cutRotated => OperationKind.CutRevolve,

        o3d_baseLofted or o3d_bossLofted or o3d_cutLofted => OperationKind.Loft,
        o3d_baseEvolution or o3d_bossEvolution or o3d_cutEvolution => OperationKind.Sweep,

        o3d_fillet => OperationKind.Fillet,
        o3d_chamfer => OperationKind.Chamfer,
        o3d_hole => OperationKind.Hole,
        o3d_shellOperation or o3d_thinWall => OperationKind.Shell,
        o3d_draftOperation => OperationKind.Draft,
        o3d_rib => OperationKind.Rib,
        o3d_threadDescription => OperationKind.Thread,

        o3d_planeOffset or o3d_planeAngle or o3d_plane3Points or
        o3d_planeNormalToEdge or o3d_planeTangentToFace or o3d_planeNormalToSurface
            => OperationKind.Plane,

        o3d_axis2Points or o3d_axis2Planes or o3d_axisEdge or
        o3d_axisConeFace or o3d_axisOperation
            => OperationKind.Axis,

        o3d_pointByCoordinates => OperationKind.Point,

        o3d_mirrorOperation or o3d_mirrorAllOperation => OperationKind.Mirror,
        o3d_circularCopy or o3d_directionCopy or o3d_curveCopy or o3d_pointsCopy
            => OperationKind.Pattern,

        o3d_assemblyComponent => OperationKind.Component,
        o3d_part or o3d_assembly => OperationKind.Root,

        _ => OperationKind.Unknown,
    };

    /// <summary>
    /// Возвращает человекочитаемое русское имя типа операции.
    /// </summary>
    public static string ToTypeName(int rawType) => rawType switch
    {
        o3d_sketch => "Эскиз",

        o3d_baseExtrusion => "Операция выдавливания",
        o3d_bossExtrusion => "Приклеить выдавливанием",
        o3d_cutExtrusion => "Вырезать выдавливанием",

        o3d_baseRotated => "Операция вращения",
        o3d_bossRotated => "Приклеить вращением",
        o3d_cutRotated => "Вырезать вращением",

        o3d_baseLofted => "Операция по сечениям",
        o3d_bossLofted => "Приклеить по сечениям",
        o3d_cutLofted => "Вырезать по сечениям",

        o3d_baseEvolution => "Кинематическая операция",
        o3d_bossEvolution => "Приклеить кинематически",
        o3d_cutEvolution => "Вырезать кинематически",

        o3d_fillet => "Скругление",
        o3d_chamfer => "Фаска",
        o3d_hole => "Отверстие",
        o3d_shellOperation => "Оболочка",
        o3d_thinWall => "Тонкостенный элемент",
        o3d_draftOperation => "Уклон",
        o3d_rib => "Ребро жёсткости",
        o3d_threadDescription => "Условное обозначение резьбы",

        o3d_planeOffset => "Смещённая плоскость",
        o3d_planeAngle => "Плоскость под углом",
        o3d_plane3Points => "Плоскость через 3 точки",
        o3d_planeNormalToEdge => "Плоскость, нормальная к ребру",
        o3d_planeTangentToFace => "Плоскость, касательная к грани",
        o3d_planeNormalToSurface => "Плоскость, нормальная к поверхности",

        o3d_axis2Points => "Ось через 2 точки",
        o3d_axis2Planes => "Ось пересечения плоскостей",
        o3d_axisEdge => "Ось через ребро",
        o3d_axisConeFace => "Ось конической грани",
        o3d_axisOperation => "Ось операции",

        o3d_pointByCoordinates => "Точка по координатам",

        o3d_mirrorOperation => "Зеркальный массив",
        o3d_mirrorAllOperation => "Зеркально отразить всё",
        o3d_circularCopy => "Круговой массив",
        o3d_directionCopy => "Массив по сетке",
        o3d_curveCopy => "Массив по кривой",
        o3d_pointsCopy => "Массив по точкам",

        o3d_assemblyComponent => "Компонент сборки",
        o3d_part => "Деталь",
        o3d_assembly => "Сборка",

        _ => $"Тип {rawType}",
    };
}

/// <summary>
/// Типы примитивов эскиза (значения из <c>ksObjectType</c> для 2D-объектов).
/// </summary>
public static class Sketch2dTypes
{
    public const int LINESEG    = 1;
    public const int CIRCLE     = 2;
    public const int ELLIPSE    = 3;
    public const int ARC        = 4;
    public const int POINT      = 5;
    public const int RECTANGLE  = 6;
    public const int POLYLINE   = 7;
    public const int CONTOUR    = 8;
    public const int NURBS      = 9;
    public const int BEZIER     = 10;
    public const int SPLINE     = 11;
    public const int REGULAR_POLYGON = 12;
    public const int LINE       = 13;          // прямая
    public const int ELLIPSE_ARC = 14;
    public const int TEXT       = 16;
    public const int HATCH      = 24;
    public const int DIMENSION_LIN = 51;
    public const int DIMENSION_DIA = 52;
    public const int DIMENSION_RAD = 53;
    public const int DIMENSION_ANG = 54;

    public static SketchPrimitiveKind ToKind(int rawType) => rawType switch
    {
        POINT => SketchPrimitiveKind.Point,
        LINESEG => SketchPrimitiveKind.LineSegment,
        LINE => SketchPrimitiveKind.Line,
        ARC => SketchPrimitiveKind.Arc,
        CIRCLE => SketchPrimitiveKind.Circle,
        ELLIPSE => SketchPrimitiveKind.Ellipse,
        ELLIPSE_ARC => SketchPrimitiveKind.EllipseArc,
        SPLINE or BEZIER => SketchPrimitiveKind.Spline,
        NURBS => SketchPrimitiveKind.NurbsCurve,
        POLYLINE or CONTOUR => SketchPrimitiveKind.Polyline,
        RECTANGLE => SketchPrimitiveKind.Rectangle,
        REGULAR_POLYGON => SketchPrimitiveKind.RegularPolygon,
        TEXT => SketchPrimitiveKind.Text,
        HATCH => SketchPrimitiveKind.Hatching,
        DIMENSION_LIN or DIMENSION_DIA or DIMENSION_RAD or DIMENSION_ANG
            => SketchPrimitiveKind.Dimension,
        _ => SketchPrimitiveKind.Unknown,
    };

    public static string ToDisplay(SketchPrimitiveKind kind) => kind switch
    {
        SketchPrimitiveKind.Point => "Точка",
        SketchPrimitiveKind.LineSegment => "Отрезок",
        SketchPrimitiveKind.Line => "Прямая",
        SketchPrimitiveKind.Arc => "Дуга",
        SketchPrimitiveKind.Circle => "Окружность",
        SketchPrimitiveKind.Ellipse => "Эллипс",
        SketchPrimitiveKind.EllipseArc => "Дуга эллипса",
        SketchPrimitiveKind.Spline => "Сплайн",
        SketchPrimitiveKind.NurbsCurve => "NURBS-кривая",
        SketchPrimitiveKind.Polyline => "Ломаная",
        SketchPrimitiveKind.Rectangle => "Прямоугольник",
        SketchPrimitiveKind.RegularPolygon => "Многоугольник",
        SketchPrimitiveKind.Text => "Текст",
        SketchPrimitiveKind.Hatching => "Штриховка",
        SketchPrimitiveKind.Dimension => "Размер",
        SketchPrimitiveKind.Construction => "Вспомогательный объект",
        SketchPrimitiveKind.Projection => "Проекция",
        _ => "Неизвестный объект",
    };
}
