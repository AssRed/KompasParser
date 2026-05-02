using System.Windows;
using KompasParser.UI.ViewModels;
using Microsoft.Win32;

namespace KompasParser.UI.Views;

/// <summary>Окно настроек приложения.</summary>
public partial class SettingsWindow : Window
{
    private readonly AppSettings _settings;

    public SettingsWindow(AppSettings settings)
    {
        InitializeComponent();
        _settings = settings ?? throw new ArgumentNullException(nameof(settings));

        JsonPathBox.Text = _settings.DefaultJsonPath;
        ExcelPathBox.Text = _settings.DefaultExcelPath;
        KompasExeBox.Text = _settings.KompasExePath;
        AutoStartCheck.IsChecked = _settings.AutoStartKompas;
        MakeVisibleCheck.IsChecked = _settings.MakeKompasVisible;
        AutoRefreshCheck.IsChecked = _settings.AutoRefreshOnDocumentChange;
    }

    private void BrowseJson_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new SaveFileDialog { Filter = "JSON (*.json)|*.json", FileName = "result.json" };
        if (dlg.ShowDialog() == true) JsonPathBox.Text = dlg.FileName;
    }

    private void BrowseExcel_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new SaveFileDialog { Filter = "Excel (*.xlsx)|*.xlsx", FileName = "operations.xlsx" };
        if (dlg.ShowDialog() == true) ExcelPathBox.Text = dlg.FileName;
    }

    private void BrowseKompasExe_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new OpenFileDialog { Filter = "Исполняемый (*.exe)|*.exe", FileName = "KOMPAS.exe" };
        if (dlg.ShowDialog() == true) KompasExeBox.Text = dlg.FileName;
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        _settings.DefaultJsonPath = JsonPathBox.Text?.Trim() ?? string.Empty;
        _settings.DefaultExcelPath = ExcelPathBox.Text?.Trim() ?? string.Empty;
        _settings.KompasExePath = KompasExeBox.Text?.Trim() ?? string.Empty;
        _settings.AutoStartKompas = AutoStartCheck.IsChecked == true;
        _settings.MakeKompasVisible = MakeVisibleCheck.IsChecked == true;
        _settings.AutoRefreshOnDocumentChange = AutoRefreshCheck.IsChecked == true;
        _settings.Save();
        DialogResult = true;
        Close();
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}
