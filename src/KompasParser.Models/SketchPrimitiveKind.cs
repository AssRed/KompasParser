namespace KompasParser.Models;

/// <summary>
/// Тип примитива в эскизе. Соответствует основным геометрическим типам
/// КОМПАС-3D (отрезок, дуга, окружность, NURBS, точка и т.д.).
/// </summary>
public enum SketchPrimitiveKind
{
    Unknown,
    Point,
    LineSegment,
    Line,
    Arc,
    Circle,
    Ellipse,
    EllipseArc,
    Spline,
    NurbsCurve,
    Polyline,
    Rectangle,
    RegularPolygon,
    Text,
    Hatching,
    Dimension,
    Construction,
    /// <summary>Объект, импортированный по проекции.</summary>
    Projection,
}
