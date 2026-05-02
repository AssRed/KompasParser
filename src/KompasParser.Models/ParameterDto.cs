using System.Text.Json.Serialization;

namespace KompasParser.Models;

/// <summary>
/// Произвольный параметр операции (имя + значение + единица измерения).
/// Хранит значения как <see cref="string"/>, чтобы безопасно сериализовать
/// разнотипные данные из COM (double / bool / int / enum).
/// </summary>
public sealed class ParameterDto
{
    /// <summary>Человекочитаемое имя параметра (например, «Глубина»).</summary>
    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    /// <summary>Значение параметра в строковом представлении.</summary>
    [JsonPropertyName("value")]
    public string? Value { get; set; }

    /// <summary>Единица измерения (мм, °, безразмерное).</summary>
    [JsonPropertyName("unit")]
    public string? Unit { get; set; }

    /// <summary>Категория/группа (например, «Направление»). Опционально.</summary>
    [JsonPropertyName("group")]
    public string? Group { get; set; }

    public ParameterDto() { }

    public ParameterDto(string name, string? value, string? unit = null, string? group = null)
    {
        Name = name;
        Value = value;
        Unit = unit;
        Group = group;
    }

    public override string ToString() => string.IsNullOrEmpty(Unit)
        ? $"{Name} = {Value}"
        : $"{Name} = {Value} {Unit}";
}
