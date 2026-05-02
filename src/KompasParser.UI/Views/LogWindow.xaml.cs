using System.IO;
using System.Text;
using System.Windows;
using KompasParser.Core;
using Microsoft.Win32;

namespace KompasParser.UI.Views;

/// <summary>Окно журнала событий.</summary>
public partial class LogWindow : Window
{
    private readonly ComLogger _logger;

    public LogWindow(ComLogger logger)
    {
        InitializeComponent();
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        Grid.ItemsSource = _logger.Entries;
    }

    private void CopyAll_Click(object sender, RoutedEventArgs e)
    {
        var sb = new StringBuilder();
        foreach (var entry in _logger.Entries)
            sb.AppendLine(entry.ToString());
        try
        {
            Clipboard.SetText(sb.ToString());
        }
        catch
        {
            MessageBox.Show("Не удалось скопировать в буфер обмена.", "KompasParser",
                MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void SaveLog_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new SaveFileDialog
        {
            Filter = "Текстовый файл (*.txt)|*.txt|Лог-файл (*.log)|*.log",
            FileName = $"kompasparser-{DateTime.Now:yyyyMMdd-HHmmss}.log",
        };
        if (dlg.ShowDialog() != true) return;

        try
        {
            var sb = new StringBuilder();
            foreach (var entry in _logger.Entries)
                sb.AppendLine(entry.ToString());
            File.WriteAllText(dlg.FileName, sb.ToString(), Encoding.UTF8);
        }
        catch (Exception ex)
        {
            MessageBox.Show("Ошибка сохранения: " + ex.Message, "KompasParser",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void Clear_Click(object sender, RoutedEventArgs e)
    {
        _logger.Clear();
    }
}
