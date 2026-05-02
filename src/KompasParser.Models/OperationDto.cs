using System.Text.Json.Serialization;

namespace KompasParser.Models;

/// <summary>
/// DTO одной операции дерева построения. Используется для сериализации
/// в JSON и для биндингов в UI.
/// </summary>
public sealed class OperationDto
{
    /// <summary>Стабильный идентификатор узла (генерируется парсером).</summary>
    [JsonPropertyName("id")]
    public string Id { get; set; } = Guid.NewGuid().ToString("N");

    /// <summary>Имя операции, как оно показано в дереве КОМПАС.</summary>
    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    /// <summary>«Сырой» идентификатор типа из API КОМПАС (число).</summary>
    [JsonPropertyName("rawType")]
    public int RawType { get; set; }

    /// <summary>Категория операции, нормализованная парсером.</summary>
    [JsonPropertyName("kind")]
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public OperationKind Kind { get; set; } = OperationKind.Unknown;

    /// <summary>Текстовое имя типа операции (например, «Операция выдавливания»).</summary>
    [JsonPropertyName("typeName")]
    public string TypeName { get; set; } = string.Empty;

    /// <summary>Подавлена ли операция в дереве.</summary>
    [JsonPropertyName("isSuppressed")]
    public bool IsSuppressed { get; set; }

    /// <summary>Видима ли операция (флаг отображения).</summary>
    [JsonPropertyName("isVisible")]
    public bool IsVisible { get; set; } = true;

    /// <summary>Признак: входит ли операция в результат построения тела.</summary>
    [JsonPropertyName("isExcluded")]
    public bool IsExcluded { get; set; }

    /// <summary>Дочерние узлы (вложенные операции / эскизы).</summary>
    [JsonPropertyName("children")]
    public List<OperationDto> Children { get; set; } = new();

    /// <summary>Список параметров операции.</summary>
    [JsonPropertyName("parameters")]
    public List<ParameterDto> Parameters { get; set; } = new();

    /// <summary>Информация по эскизу — заполняется только для операций-эскизов.</summary>
    [JsonPropertyName("sketch")]
    public SketchInfoDto? Sketch { get; set; }

    /// <summary>Свободный текст с заметкой/ошибкой парсера, если что-то не удалось прочитать.</summary>
    [JsonPropertyName("note")]
    public string? Note { get; set; }
}
