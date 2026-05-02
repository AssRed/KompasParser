using System.Runtime.Versioning;
using KompasParser.Models;

namespace KompasParser.Core;

/// <summary>
/// Прогресс-уведомление от парсера. Используется для прогресс-бара в UI.
/// </summary>
public sealed record ParseProgress(int Processed, int? Total, string Status)
{
    public double? Percent => Total is { } t and > 0 ? Math.Min(100.0, Processed * 100.0 / t) : null;
}

/// <summary>
/// Рекурсивно обходит дерево построения детали/сборки КОМПАС-3D и формирует
/// иерархию <see cref="OperationDto"/>.
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class FeatureTreeWalker
{
    private readonly ComLogger _logger;
    private readonly OperationParameterReader _paramReader;
    private readonly SketchAnalyzer _sketchAnalyzer;

    public FeatureTreeWalker(ComLogger logger,
                             OperationParameterReader paramReader,
                             SketchAnalyzer sketchAnalyzer)
    {
        _logger = logger;
        _paramReader = paramReader;
        _sketchAnalyzer = sketchAnalyzer;
    }

    /// <summary>Сколько операций уже прочитано (для прогресса).</summary>
    public int ProcessedCount { get; private set; }

    /// <summary>Сколько эскизов прочитано.</summary>
    public int SketchesCount { get; private set; }

    /// <summary>
    /// Обходит дерево построения активного 3D-документа (детали или сборки).
    /// </summary>
    /// <param name="documentObj">Объект документа КОМПАС (<c>IKompasDocument3D</c>).</param>
    /// <param name="progress">Колбэк прогресса (опционально).</param>
    /// <param name="cancellationToken">Токен отмены.</param>
    public List<OperationDto> Walk(object documentObj,
                                   IProgress<ParseProgress>? progress = null,
                                   CancellationToken cancellationToken = default)
    {
        dynamic document = documentObj;
        ProcessedCount = 0;
        SketchesCount = 0;

        var roots = new List<OperationDto>();

        try
        {
            // У IKompasDocument3D есть TopPart — корневой Part.
            dynamic? topPart = TryGet(() => document.TopPart);
            if (topPart is null)
            {
                _logger.Error("Не удалось получить TopPart активного документа.");
                return roots;
            }

            try
            {
                progress?.Report(new ParseProgress(0, null, "Чтение дерева построения..."));
                // Приводим к object, чтобы рантайм не делал dynamic-диспатч на сигнатуре с named-args.
                object topPartObj = topPart;
                WalkPart(topPartObj!, roots, 0, progress, cancellationToken);
            }
            finally
            {
                Marshal2.SafeRelease(topPart);
            }
        }
        catch (Exception ex)
        {
            _logger.Error("Ошибка обхода дерева.", ex);
        }

        return roots;
    }

    private void WalkPart(object partObj,
                          List<OperationDto> destination,
                          int depth,
                          IProgress<ParseProgress>? progress,
                          CancellationToken cancellationToken)
    {
        dynamic part = partObj;
        if (depth > 50)
        {
            _logger.Warn("Достигнута максимальная глубина рекурсии (50). Остановка.");
            return;
        }

        // У Part есть метод Features (или коллекция FeatureCollection)
        dynamic? features = TryGet(() => part.Features) ?? TryGet(() => part.FeatureCollection);
        if (features is null)
        {
            _logger.Warn("У Part нет коллекции Features.");
            return;
        }

        try
        {
            int count = SafeInt(() => features.Count) ?? 0;
            for (int i = 0; i < count; i++)
            {
                cancellationToken.ThrowIfCancellationRequested();

                dynamic? feature = null;
                try
                {
                    feature = features.Feature(i);
                    if (feature is null) feature = features.Item(i);
                }
                catch
                {
                    try { feature = features[i]; } catch { feature = null; }
                }

                if (feature is null) continue;

                var dto = ReadFeature(feature);
                destination.Add(dto);
                ProcessedCount++;
                if (dto.Sketch is not null) SketchesCount++;
                progress?.Report(new ParseProgress(ProcessedCount, count, $"Обработано: {dto.Name}"));

                // Сборочный компонент: рекурсивно обходим внутренние Features
                if (dto.Kind == OperationKind.Component)
                {
                    dynamic? subPart = TryGet(() => feature.GetDefinition()?.GetEmbodiment());
                    if (subPart is null)
                        subPart = TryGet(() => feature.GetDefinition());
                    if (subPart is not null)
                    {
                        object subPartObj = subPart!;
                        try { WalkPart(subPartObj, dto.Children, depth + 1, progress, cancellationToken); }
                        finally { Marshal2.SafeRelease(subPart); }
                    }
                }

                // Группа / Macro
                if (TryGet(() => feature.IsContainer) is bool isContainer && isContainer)
                {
                    dynamic? sub = TryGet(() => feature.GetDefinition());
                    if (sub is not null)
                    {
                        object subObj = sub!;
                        try { WalkPart(subObj, dto.Children, depth + 1, progress, cancellationToken); }
                        finally { Marshal2.SafeRelease(sub); }
                    }
                }

                Marshal2.SafeRelease(feature);
            }
        }
        catch (OperationCanceledException) { throw; }
        catch (Exception ex)
        {
            _logger.Error("Ошибка перебора Features.", ex);
        }
        finally
        {
            Marshal2.SafeRelease(features);
        }
    }

    private OperationDto ReadFeature(dynamic feature)
    {
        var dto = new OperationDto();
        try
        {
            dto.Name = SafeString(() => feature.name as string) ?? "Без имени";
            dto.RawType = SafeInt(() => (int)feature.FeatureType) ?? 0;
            if (dto.RawType == 0)
                dto.RawType = SafeInt(() => (int)feature.type) ?? 0;
            dto.Kind = KompasObjectTypes.ToKind(dto.RawType);
            dto.TypeName = KompasObjectTypes.ToTypeName(dto.RawType);

            dto.IsSuppressed = SafeBool(() => feature.Excluded) ?? false;
            dto.IsExcluded = dto.IsSuppressed;
            dto.IsVisible = !(SafeBool(() => feature.Hidden) ?? false);

            // Параметры
            dto.Parameters = _paramReader.Read(feature, dto.RawType);

            // Если это эскиз — анализируем его
            if (dto.Kind == OperationKind.Sketch)
            {
                dto.Sketch = _sketchAnalyzer.Analyze(feature, dto.Name);
            }
        }
        catch (Exception ex)
        {
            dto.Note = "Ошибка чтения операции: " + ex.Message;
            _logger.Warn(dto.Note, ex);
        }
        return dto;
    }

    // ====== helpers ======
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
}
