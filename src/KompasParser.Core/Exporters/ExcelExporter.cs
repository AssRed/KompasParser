using ClosedXML.Excel;
using KompasParser.Models;

namespace KompasParser.Core.Exporters;

/// <summary>
/// Экспортирует плоскую таблицу операций (с раскрытием иерархии) в xlsx.
/// </summary>
public static class ExcelExporter
{
    public static void Save(DocumentDto dto, string path)
    {
        if (dto is null) throw new ArgumentNullException(nameof(dto));
        if (string.IsNullOrWhiteSpace(path)) throw new ArgumentException("Путь не задан.", nameof(path));

        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("Операции");

        // Заголовки
        var headers = new[]
        {
            "Уровень", "Имя", "Тип", "Категория", "Подавлена", "Видима",
            "Эскиз: объектов", "Эскиз: сводка", "Параметры",
        };
        for (int i = 0; i < headers.Length; i++)
        {
            ws.Cell(1, i + 1).Value = headers[i];
            ws.Cell(1, i + 1).Style.Font.Bold = true;
            ws.Cell(1, i + 1).Style.Fill.BackgroundColor = XLColor.LightGray;
        }

        int row = 2;
        foreach (var n in dto.Root)
            row = WriteRow(ws, n, level: 0, row);

        ws.Columns().AdjustToContents();
        ws.SheetView.FreezeRows(1);

        // Лист сводки
        var summary = wb.Worksheets.Add("Сводка");
        summary.Cell("A1").Value = "Документ:"; summary.Cell("B1").Value = dto.FileName;
        summary.Cell("A2").Value = "Путь:"; summary.Cell("B2").Value = dto.FilePath ?? "—";
        summary.Cell("A3").Value = "Тип:"; summary.Cell("B3").Value = dto.DocumentType;
        summary.Cell("A4").Value = "КОМПАС:"; summary.Cell("B4").Value = dto.KompasVersion ?? "—";
        summary.Cell("A5").Value = "Парсинг:"; summary.Cell("B5").Value = dto.ParsedAt.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss");
        summary.Cell("A6").Value = "Операций:"; summary.Cell("B6").Value = dto.OperationsCount;
        summary.Cell("A7").Value = "Эскизов:"; summary.Cell("B7").Value = dto.SketchesCount;
        summary.Range("A1:A7").Style.Font.Bold = true;
        summary.Columns().AdjustToContents();

        wb.SaveAs(path);
    }

    private static int WriteRow(IXLWorksheet ws, OperationDto node, int level, int row)
    {
        ws.Cell(row, 1).Value = level;
        ws.Cell(row, 2).Value = new string(' ', level * 2) + node.Name;
        ws.Cell(row, 3).Value = node.TypeName;
        ws.Cell(row, 4).Value = node.Kind.ToString();
        ws.Cell(row, 5).Value = node.IsSuppressed ? "Да" : "Нет";
        ws.Cell(row, 6).Value = node.IsVisible ? "Да" : "Нет";
        if (node.Sketch is not null)
        {
            ws.Cell(row, 7).Value = node.Sketch.TotalObjects;
            ws.Cell(row, 8).Value = node.Sketch.Summary;
        }
        if (node.Parameters.Count > 0)
        {
            ws.Cell(row, 9).Value = string.Join("; ", node.Parameters.Select(p => p.ToString()));
        }
        if (node.IsSuppressed)
            ws.Row(row).Style.Font.FontColor = XLColor.Gray;

        row++;
        foreach (var c in node.Children)
            row = WriteRow(ws, c, level + 1, row);
        return row;
    }
}
