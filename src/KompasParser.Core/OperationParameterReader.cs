using System.Globalization;
using System.Runtime.Versioning;
using KompasParser.Models;

namespace KompasParser.Core;

/// <summary>
/// Извлекает специфические параметры операций КОМПАС-3D (выдавливание,
/// вращение, отверстие, скругление, фаска, оболочка и т.д.). Для типов
/// операций, которые мы не знаем явно, возвращает базовые свойства.
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class OperationParameterReader
{
    private readonly ComLogger _logger;

    public OperationParameterReader(ComLogger logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Прочитать параметры одной операции. <paramref name="entity"/> — это
    /// объект <c>IFeature7</c>; <paramref name="rawType"/> — код из API.
    /// </summary>
    public List<ParameterDto> Read(dynamic entity, int rawType)
    {
        var list = new List<ParameterDto>();

        try
        {
            dynamic? def = TryGet(() => entity.GetDefinition());
            if (def is null)
            {
                list.Add(new ParameterDto("Состояние", "Нет определения"));
                return list;
            }

            try
            {
                switch (rawType)
                {
                    case KompasObjectTypes.o3d_baseExtrusion:
                    case KompasObjectTypes.o3d_bossExtrusion:
                    case KompasObjectTypes.o3d_cutExtrusion:
                        ReadExtrusion(def, list);
                        break;

                    case KompasObjectTypes.o3d_baseRotated:
                    case KompasObjectTypes.o3d_bossRotated:
                    case KompasObjectTypes.o3d_cutRotated:
                        ReadRotation(def, list);
                        break;

                    case KompasObjectTypes.o3d_fillet:
                        ReadFillet(def, list);
                        break;

                    case KompasObjectTypes.o3d_chamfer:
                        ReadChamfer(def, list);
                        break;

                    case KompasObjectTypes.o3d_hole:
                        ReadHole(def, list);
                        break;

                    case KompasObjectTypes.o3d_shellOperation:
                    case KompasObjectTypes.o3d_thinWall:
                        ReadShell(def, list);
                        break;

                    case KompasObjectTypes.o3d_draftOperation:
                        ReadDraft(def, list);
                        break;

                    case KompasObjectTypes.o3d_rib:
                        ReadRib(def, list);
                        break;

                    case KompasObjectTypes.o3d_circularCopy:
                        ReadCircularPattern(def, list);
                        break;

                    case KompasObjectTypes.o3d_directionCopy:
                        ReadGridPattern(def, list);
                        break;

                    case KompasObjectTypes.o3d_baseLofted:
                    case KompasObjectTypes.o3d_bossLofted:
                    case KompasObjectTypes.o3d_cutLofted:
                        ReadLoft(def, list);
                        break;

                    case KompasObjectTypes.o3d_baseEvolution:
                    case KompasObjectTypes.o3d_bossEvolution:
                    case KompasObjectTypes.o3d_cutEvolution:
                        ReadSweep(def, list);
                        break;

                    case KompasObjectTypes.o3d_threadDescription:
                        ReadThread(def, list);
                        break;

                    case KompasObjectTypes.o3d_planeOffset:
                        ReadPlaneOffset(def, list);
                        break;
                }
            }
            finally
            {
                Marshal2.SafeRelease(def);
            }
        }
        catch (Exception ex)
        {
            _logger.Warn($"Ошибка чтения параметров операции (rawType={rawType}).", ex);
            list.Add(new ParameterDto("Ошибка", ex.Message));
        }

        return list;
    }

    // ============== Конкретные операции =================

    private void ReadExtrusion(dynamic def, List<ParameterDto> list)
    {
        AddParam(list, "Направление", DirectionToString(SafeInt(() => def.directionType)));
        AddParam(list, "Глубина (прямое)", SafeDouble(() => def.depthForward), "мм");
        AddParam(list, "Глубина (обратное)", SafeDouble(() => def.depthReverse), "мм");
        AddParam(list, "Угол уклона (прямое)", SafeDouble(() => def.draftValueForward), "°");
        AddParam(list, "Угол уклона (обратное)", SafeDouble(() => def.draftValueReverse), "°");
        AddParam(list, "Уклон наружу (прямое)", SafeBool(() => def.draftOutwardForward));
        AddParam(list, "Уклон наружу (обратное)", SafeBool(() => def.draftOutwardReverse));
        AddParam(list, "Тонкостенный", SafeBool(() => def.IsThin()));
        AddParam(list, "Толщина (прямое)", SafeDouble(() => def.thinThicknessForward), "мм");
        AddParam(list, "Толщина (обратное)", SafeDouble(() => def.thinThicknessReverse), "мм");

        // эскиз источника
        AddParam(list, "Эскиз", TryGetSketchName(() => def.GetSketch()));
    }

    private void ReadRotation(dynamic def, List<ParameterDto> list)
    {
        AddParam(list, "Тип вращения", RotationToString(SafeInt(() => def.toroidShapeType)));
        AddParam(list, "Направление", DirectionToString(SafeInt(() => def.directionType)));
        AddParam(list, "Угол прямой", SafeDouble(() => def.angleForward), "°");
        AddParam(list, "Угол обратный", SafeDouble(() => def.angleReverse), "°");
        AddParam(list, "Тонкостенный", SafeBool(() => def.IsThin()));
        AddParam(list, "Толщина (прямое)", SafeDouble(() => def.thinThicknessForward), "мм");
        AddParam(list, "Толщина (обратное)", SafeDouble(() => def.thinThicknessReverse), "мм");
        AddParam(list, "Эскиз", TryGetSketchName(() => def.GetSketch()));
    }

    private void ReadFillet(dynamic def, List<ParameterDto> list)
    {
        AddParam(list, "Радиус", SafeDouble(() => def.radius), "мм");
        AddParam(list, "Тип скругления", FilletTypeToString(SafeInt(() => def.tangent)));
        AddParam(list, "Сохранять кромку", SafeBool(() => def.continueByTangent));
        int? edgeCount = TryArrayCount(() => def.array());
        AddParam(list, "Кол-во рёбер", edgeCount?.ToString());
    }

    private void ReadChamfer(dynamic def, List<ParameterDto> list)
    {
        AddParam(list, "Тип фаски", ChamferTypeToString(SafeInt(() => def.chamferType)));
        AddParam(list, "Длина 1", SafeDouble(() => def.distance1), "мм");
        AddParam(list, "Длина 2", SafeDouble(() => def.distance2), "мм");
        AddParam(list, "Угол", SafeDouble(() => def.angle), "°");
        int? edgeCount = TryArrayCount(() => def.array());
        AddParam(list, "Кол-во рёбер", edgeCount?.ToString());
    }

    private void ReadHole(dynamic def, List<ParameterDto> list)
    {
        AddParam(list, "Тип отверстия", SafeString(() => def.type as string));
        AddParam(list, "Диаметр", SafeDouble(() => def.diameter), "мм");
        AddParam(list, "Глубина", SafeDouble(() => def.depth), "мм");
        AddParam(list, "Угол на дне", SafeDouble(() => def.angle), "°");
        AddParam(list, "Сквозное", SafeBool(() => def.through));
        AddParam(list, "Контрболтование", SafeBool(() => def.counterboreOnTop));
    }

    private void ReadShell(dynamic def, List<ParameterDto> list)
    {
        AddParam(list, "Толщина наружу", SafeDouble(() => def.thickness), "мм");
        AddParam(list, "Толщина внутрь", SafeDouble(() => def.thicknessInside), "мм");
        AddParam(list, "Снаружи", SafeBool(() => def.thinType));
    }

    private void ReadDraft(dynamic def, List<ParameterDto> list)
    {
        AddParam(list, "Угол уклона", SafeDouble(() => def.angle), "°");
        AddParam(list, "Уклон наружу", SafeBool(() => def.draftOutward));
    }

    private void ReadRib(dynamic def, List<ParameterDto> list)
    {
        AddParam(list, "Толщина", SafeDouble(() => def.thickness), "мм");
        AddParam(list, "Уклон", SafeDouble(() => def.draftValue), "°");
        AddParam(list, "Параллельно плоскости эскиза", SafeBool(() => def.directionType));
        AddParam(list, "Эскиз", TryGetSketchName(() => def.GetSketch()));
    }

    private void ReadCircularPattern(dynamic def, List<ParameterDto> list)
    {
        AddParam(list, "Кол-во экземпляров", SafeInt(() => def.count1)?.ToString());
        AddParam(list, "Полный круг", SafeBool(() => def.fullRound));
        AddParam(list, "Угол", SafeDouble(() => def.step1), "°");
    }

    private void ReadGridPattern(dynamic def, List<ParameterDto> list)
    {
        AddParam(list, "Экземпляров (1-я ось)", SafeInt(() => def.count1)?.ToString());
        AddParam(list, "Шаг (1-я ось)", SafeDouble(() => def.step1), "мм");
        AddParam(list, "Экземпляров (2-я ось)", SafeInt(() => def.count2)?.ToString());
        AddParam(list, "Шаг (2-я ось)", SafeDouble(() => def.step2), "мм");
    }

    private void ReadLoft(dynamic def, List<ParameterDto> list)
    {
        AddParam(list, "Замкнут", SafeBool(() => def.closed));
        AddParam(list, "По осевой линии", SafeBool(() => def.byCenterLine));
        AddParam(list, "Тонкостенный", SafeBool(() => def.IsThin()));
    }

    private void ReadSweep(dynamic def, List<ParameterDto> list)
    {
        AddParam(list, "Тип сохранения сечения", SafeInt(() => def.sketchShiftType)?.ToString());
        AddParam(list, "Тонкостенный", SafeBool(() => def.IsThin()));
        AddParam(list, "Толщина 1", SafeDouble(() => def.thinThicknessForward), "мм");
        AddParam(list, "Толщина 2", SafeDouble(() => def.thinThicknessReverse), "мм");
    }

    private void ReadThread(dynamic def, List<ParameterDto> list)
    {
        AddParam(list, "Шаг", SafeDouble(() => def.threadStep), "мм");
        AddParam(list, "Длина", SafeDouble(() => def.threadLength), "мм");
        AddParam(list, "Диаметр", SafeDouble(() => def.threadDiameter), "мм");
        AddParam(list, "Тип резьбы", SafeString(() => def.threadType as string));
    }

    private void ReadPlaneOffset(dynamic def, List<ParameterDto> list)
    {
        AddParam(list, "Смещение", SafeDouble(() => def.offset), "мм");
        AddParam(list, "Обратное направление", SafeBool(() => def.direction));
    }

    // ===================== helpers =====================

    private static void AddParam(List<ParameterDto> list, string name, string? value, string? unit = null)
    {
        if (value is null) return;
        list.Add(new ParameterDto(name, value, unit));
    }

    private static void AddParam(List<ParameterDto> list, string name, bool? value)
    {
        if (value is null) return;
        list.Add(new ParameterDto(name, value.Value ? "Да" : "Нет"));
    }

    private static void AddParam(List<ParameterDto> list, string name, double? value, string unit)
    {
        if (value is null) return;
        list.Add(new ParameterDto(name, value.Value.ToString("0.######", CultureInfo.InvariantCulture), unit));
    }

    private static dynamic? TryGet(Func<dynamic?> fn)
    {
        try { return fn(); } catch { return null; }
    }

    private static string? SafeString(Func<object?> fn)
    {
        try { return fn()?.ToString(); } catch { return null; }
    }

    private static bool? SafeBool(Func<object?> fn)
    {
        try { var v = fn(); return v is null ? null : Convert.ToBoolean(v); } catch { return null; }
    }

    private static int? SafeInt(Func<object?> fn)
    {
        try { var v = fn(); return v is null ? null : Convert.ToInt32(v); } catch { return null; }
    }

    private static double? SafeDouble(Func<object?> fn)
    {
        try { var v = fn(); return v is null ? null : Convert.ToDouble(v, CultureInfo.InvariantCulture); }
        catch { return null; }
    }

    private static int? TryArrayCount(Func<object?> fn)
    {
        try
        {
            var arr = fn();
            if (arr is Array a) return a.Length;
            return null;
        }
        catch { return null; }
    }

    private string? TryGetSketchName(Func<object?> fn)
    {
        try
        {
            dynamic? sk = fn() as dynamic;
            if (sk is null) return null;
            string? name = SafeString(() => sk.name as string);
            Marshal2.SafeRelease(sk);
            return name;
        }
        catch { return null; }
    }

    private static string DirectionToString(int? d) => d switch
    {
        0 => "Прямое",
        1 => "Обратное",
        2 => "Двустороннее",
        3 => "Симметрично",
        null => "—",
        _ => $"Тип {d}",
    };

    private static string RotationToString(int? t) => t switch
    {
        0 => "Сфероид",
        1 => "Тороид",
        null => "—",
        _ => $"Тип {t}",
    };

    private static string FilletTypeToString(int? t) => t switch
    {
        0 => "По радиусу",
        1 => "Постоянный",
        null => "—",
        _ => $"Тип {t}",
    };

    private static string ChamferTypeToString(int? t) => t switch
    {
        0 => "По двум сторонам",
        1 => "По стороне и углу",
        null => "—",
        _ => $"Тип {t}",
    };
}
