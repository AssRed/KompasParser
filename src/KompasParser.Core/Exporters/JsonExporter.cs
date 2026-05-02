using System.IO;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;
using KompasParser.Models;

namespace KompasParser.Core.Exporters;

/// <summary>
/// Сохраняет результат парсинга в JSON-файл (UTF-8, с отступами,
/// с поддержкой кириллицы без экранирования).
/// </summary>
public static class JsonExporter
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.Create(UnicodeRanges.All),
        DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull,
    };

    public static async Task SaveAsync(DocumentDto dto, string path, CancellationToken cancellationToken = default)
    {
        if (dto is null) throw new ArgumentNullException(nameof(dto));
        if (string.IsNullOrWhiteSpace(path)) throw new ArgumentException("Путь не задан.", nameof(path));

        var dir = Path.GetDirectoryName(Path.GetFullPath(path));
        if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            Directory.CreateDirectory(dir);

        await using var fs = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None);
        await JsonSerializer.SerializeAsync(fs, dto, Options, cancellationToken);
    }

    public static string Serialize(DocumentDto dto) => JsonSerializer.Serialize(dto, Options);
}
