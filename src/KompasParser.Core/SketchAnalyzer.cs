using System.Runtime.Versioning;
using KompasParser.Models;

namespace KompasParser.Core;

/// <summary>
/// Анализирует один эскиз КОМПАС-3D: входит в режим редактирования эскиза,
/// извлекает из <c>ksDocument2D</c> все примитивы и формирует сводку.
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class SketchAnalyzer
{
    private readonly ComLogger _logger;

    public SketchAnalyzer(ComLogger logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Анализирует эскиз. <paramref name="sketchEntity"/> — это объект API7
    /// (<c>IFeature7</c>) типа <c>o3d_sketch</c>.
    /// </summary>
    public SketchInfoDto Analyze(dynamic sketchEntity, string entityName)
    {
        var dto = new SketchInfoDto { Name = entityName };

        // Получаем интерфейс ksSketchDefinition (определение эскиза)
        dynamic? sketchDef = TryGet(() => sketchEntity.GetDefinition());
        if (sketchDef is null)
        {
            dto.Summary = "Не удалось получить определение эскиза";
            return dto;
        }

        try
        {
            // Признак замкнутости/подавлен
            dto.IsSuppressed = SafeBool(() => sketchEntity.Hidden, false) ||
                               SafeBool(() => sketchEntity.Excluded, false);
            dto.IsClosed = SafeNullableBool(() => sketchDef.IsClosed());

            // Имя плоскости
            dynamic? plane = TryGet(() => sketchDef.GetPlane());
            if (plane is not null)
            {
                dto.PlaneName = SafeString(() => plane.name as string);
                Marshal2.SafeRelease(plane);
            }

            // Получаем 2D-документ эскиза для перебора объектов
            dynamic? edit = TryGet(() => sketchDef.BeginEdit());
            if (edit is null)
            {
                dto.Summary = "Эскиз пустой или недоступен для чтения";
                return dto;
            }

            try
            {
                CountPrimitives(edit, dto);
            }
            finally
            {
                try { sketchDef.EndEdit(); } catch { /* ignored */ }
            }

            dto.Summary = BuildSummary(dto);
        }
        catch (Exception ex)
        {
            _logger.Warn($"Ошибка анализа эскиза «{entityName}».", ex);
            dto.Summary = "Ошибка чтения: " + ex.Message;
        }
        finally
        {
            Marshal2.SafeRelease(sketchDef);
        }

        return dto;
    }

    private void CountPrimitives(dynamic edit, SketchInfoDto dto)
    {
        // У ksDocument2D объекты ходят через ksIterator.
        // Создаём итератор всех 2D-объектов.
        dynamic? iter = null;
        try
        {
            iter = edit.GetIterator();
            if (iter is null)
            {
                _logger.Warn("Не удалось получить итератор 2D-объектов в эскизе.");
                return;
            }

            // 0 == ALL_OBJ — перебирать все типы
            try { iter.ksCreateIterator(0, 0); } catch { /* ignored */ }

            int safetyMax = 50_000;
            int count = 0;
            while (count++ < safetyMax)
            {
                dynamic? next = null;
                try { next = iter.ksMoveIterator("F"); } catch { next = null; }
                if (next is null) next = SafeFirstNumber(() => iter.ksMoveIterator("N"));

                int objRef;
                try { objRef = (int)next!; } catch { break; }
                if (objRef == 0) break;

                int rawType = SafeInt(() => (int)edit.ksGetObjParam(objRef, 0, 0)) ?? 0;
                if (rawType == 0)
                    rawType = SafeInt(() => (int)edit.GetObjParam(objRef, 0, 0)) ?? 0;

                var kind = Sketch2dTypes.ToKind(rawType);
                string display = Sketch2dTypes.ToDisplay(kind);

                if (!dto.Primitives.TryGetValue(display, out int n)) n = 0;
                dto.Primitives[display] = n + 1;
                dto.PrimitiveList.Add(display);
                dto.TotalObjects++;
            }
            try { iter.ksDeleteIterator(); } catch { /* ignored */ }
        }
        catch (Exception ex)
        {
            _logger.Warn("Ошибка перебора объектов эскиза.", ex);
        }
        finally
        {
            Marshal2.SafeRelease(iter);
        }
    }

    private static string BuildSummary(SketchInfoDto dto)
    {
        if (dto.TotalObjects == 0)
            return "Пустой эскиз";

        var parts = new List<string>();
        foreach (var kv in dto.Primitives)
            parts.Add($"{kv.Key.ToLowerInvariant()}: {kv.Value}");
        return $"{dto.TotalObjects} объект(ов) — " + string.Join(", ", parts);
    }

    // ===== helpers =====

    private static dynamic? TryGet(Func<dynamic?> fn)
    {
        try { return fn(); } catch { return null; }
    }

    private static string? SafeString(Func<object?> fn)
    {
        try { return fn()?.ToString(); } catch { return null; }
    }

    private static bool SafeBool(Func<object?> fn, bool fallback)
    {
        try { return Convert.ToBoolean(fn()); } catch { return fallback; }
    }

    private static bool? SafeNullableBool(Func<object?> fn)
    {
        try { var v = fn(); return v is null ? null : Convert.ToBoolean(v); } catch { return null; }
    }

    private static int? SafeInt(Func<int?> fn)
    {
        try { return fn(); } catch { return null; }
    }

    private static int? SafeFirstNumber(Func<object?> fn)
    {
        try { var v = fn(); return v is null ? null : Convert.ToInt32(v); } catch { return null; }
    }
}
