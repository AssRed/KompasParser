using System.IO;
using System.Runtime.Versioning;
using KompasParser.Models;

namespace KompasParser.Core;

/// <summary>
/// Высокоуровневый фасад: подключается к КОМПАС, находит активный 3D-документ,
/// запускает обход дерева и возвращает <see cref="DocumentDto"/>.
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class KompasParserService : IDisposable
{
    private readonly ComLogger _logger;
    private readonly KompasConnection _connection;
    private readonly OperationParameterReader _paramReader;
    private readonly SketchAnalyzer _sketchAnalyzer;
    private readonly FeatureTreeWalker _walker;

    public KompasParserService(ComLogger logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _connection = new KompasConnection(_logger);
        _paramReader = new OperationParameterReader(_logger);
        _sketchAnalyzer = new SketchAnalyzer(_logger);
        _walker = new FeatureTreeWalker(_logger, _paramReader, _sketchAnalyzer);
    }

    public ComLogger Logger => _logger;
    public KompasConnection Connection => _connection;

    /// <summary>Подключиться к КОМПАС-3D (или запустить новый экземпляр).</summary>
    public bool Connect(bool autoStart = true, string? kompasExePath = null) =>
        _connection.Connect(autoStart: autoStart, kompasExePath: kompasExePath);

    /// <summary>
    /// Распарсить активный документ. Возвращает null, если активного 3D-документа нет.
    /// </summary>
    public DocumentDto? ParseActiveDocument(IProgress<ParseProgress>? progress = null,
                                            CancellationToken cancellationToken = default)
    {
        if (!_connection.IsConnected)
        {
            if (!_connection.Connect())
            {
                _logger.Error("Нет подключения к КОМПАС-3D.");
                return null;
            }
        }

        dynamic? doc = _connection.GetActiveDocument();
        if (doc is null)
        {
            _logger.Warn("Нет активного документа в КОМПАС-3D.");
            return null;
        }

        try
        {
            object docObj = doc!;
            return ParseDocument(docObj, progress, cancellationToken);
        }
        finally
        {
            Marshal2.SafeRelease(doc);
        }
    }

    /// <summary>Распарсить переданный документ.</summary>
    public DocumentDto ParseDocument(object documentObj,
                                     IProgress<ParseProgress>? progress = null,
                                     CancellationToken cancellationToken = default)
    {
        dynamic document = documentObj;
        var dto = new DocumentDto
        {
            ParsedAt = DateTime.UtcNow,
            KompasVersion = _connection.GetVersion() ?? "—",
        };

        try
        {
            dto.FileName = SafeString(() => (object?)document.Name) ?? "Документ";
            dto.FilePath = SafeString(() => (object?)document.Path);
            dto.DocumentType = ResolveDocType(documentObj);
        }
        catch (Exception ex)
        {
            _logger.Warn("Не удалось прочитать метаданные документа.", ex);
        }

        var roots = _walker.Walk(documentObj, progress, cancellationToken);
        dto.Root = roots;
        dto.OperationsCount = CountOperations(roots);
        dto.SketchesCount = _walker.SketchesCount;

        progress?.Report(new ParseProgress(_walker.ProcessedCount, _walker.ProcessedCount, "Готово"));
        return dto;
    }

    /// <summary>Сохраняет документ в JSON.</summary>
    public Task SaveJsonAsync(DocumentDto dto, string path, CancellationToken cancellationToken = default) =>
        Exporters.JsonExporter.SaveAsync(dto, path, cancellationToken);

    /// <summary>Экспортирует таблицу операций в Excel.</summary>
    public void ExportExcel(DocumentDto dto, string path) =>
        Exporters.ExcelExporter.Save(dto, path);

    private static int CountOperations(IEnumerable<OperationDto> roots)
    {
        int n = 0;
        var stack = new Stack<OperationDto>(roots);
        while (stack.Count > 0)
        {
            var node = stack.Pop();
            n++;
            foreach (var c in node.Children) stack.Push(c);
        }
        return n;
    }

    private static string ResolveDocType(object documentObj)
    {
        dynamic document = documentObj;
        try
        {
            int t = Convert.ToInt32(document.DocumentType);
            return t switch
            {
                4 => "Part",       // ksDocumentPart
                5 => "Assembly",   // ksDocumentAssembly
                3 => "Drawing",    // ksDocumentDrawing
                _ => $"Type{t}",
            };
        }
        catch { return "Part"; }
    }

    private static string? SafeString(Func<object?> fn)
    {
        try { return fn()?.ToString(); } catch { return null; }
    }

    public void Dispose() => _connection.Dispose();
}
