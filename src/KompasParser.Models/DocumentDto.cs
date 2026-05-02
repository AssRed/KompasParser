using System.Text.Json.Serialization;

namespace KompasParser.Models;

/// <summary>
/// DTO результата парсинга — описывает документ КОМПАС-3D и дерево его операций.
/// Это корневой объект, который сериализуется в JSON.
/// </summary>
public sealed class DocumentDto
{
    /// <summary>Имя файла документа (например, «Деталь.m3d»).</summary>
    [JsonPropertyName("fileName")]
    public string FileName { get; set; } = string.Empty;

    /// <summary>Полный путь к файлу.</summary>
    [JsonPropertyName("filePath")]
    public string? FilePath { get; set; }

    /// <summary>Тип документа (Part / Assembly / Drawing).</summary>
    [JsonPropertyName("documentType")]
    public string DocumentType { get; set; } = "Part";

    /// <summary>Версия КОМПАС-3D, в которой парсилось.</summary>
    [JsonPropertyName("kompasVersion")]
    public string? KompasVersion { get; set; }

    /// <summary>Время парсинга (UTC).</summary>
    [JsonPropertyName("parsedAt")]
    public DateTime ParsedAt { get; set; } = DateTime.UtcNow;

    /// <summary>Количество прочитанных операций (включая вложенные).</summary>
    [JsonPropertyName("operationsCount")]
    public int OperationsCount { get; set; }

    /// <summary>Количество эскизов.</summary>
    [JsonPropertyName("sketchesCount")]
    public int SketchesCount { get; set; }

    /// <summary>Корневые узлы дерева построения.</summary>
    [JsonPropertyName("root")]
    public List<OperationDto> Root { get; set; } = new();
}
