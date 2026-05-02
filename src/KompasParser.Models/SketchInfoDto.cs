using System.Text.Json.Serialization;

namespace KompasParser.Models;

/// <summary>
/// Сводная информация по эскизу: количество объектов, разбивка по типам
/// примитивов и краткая сводка для отображения в UI.
/// </summary>
public sealed class SketchInfoDto
{
    /// <summary>Имя эскиза.</summary>
    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    /// <summary>Признак того, что эскиз закрыт (имеет замкнутый контур).</summary>
    [JsonPropertyName("isClosed")]
    public bool? IsClosed { get; set; }

    /// <summary>Признак подавлен ли эскиз.</summary>
    [JsonPropertyName("isSuppressed")]
    public bool IsSuppressed { get; set; }

    /// <summary>Имя плоскости / поверхности, на которой строится эскиз (если удалось определить).</summary>
    [JsonPropertyName("plane")]
    public string? PlaneName { get; set; }

    /// <summary>Полное количество объектов в эскизе.</summary>
    [JsonPropertyName("totalObjects")]
    public int TotalObjects { get; set; }

    /// <summary>Разбивка количества объектов по типам примитивов.</summary>
    [JsonPropertyName("primitives")]
    public Dictionary<string, int> Primitives { get; set; } = new();

    /// <summary>Полный список найденных примитивов в порядке обхода (опционально).</summary>
    [JsonPropertyName("primitiveList")]
    public List<string> PrimitiveList { get; set; } = new();

    /// <summary>Краткая сводка для отображения (например, «12 объектов: 4 линии, 2 дуги, 1 окружность»).</summary>
    [JsonPropertyName("summary")]
    public string Summary { get; set; } = string.Empty;
}
