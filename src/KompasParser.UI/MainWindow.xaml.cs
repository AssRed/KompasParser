using System.Windows;
using KompasParser.UI.ViewModels;
using KompasParser.UI.Views;

namespace KompasParser.UI;

/// <summary>
/// Главное окно приложения. Связывает <see cref="MainViewModel"/> с View
/// и слушает запросы на открытие диалогов (журнал, настройки).
/// </summary>
public partial class MainWindow : Window
{
    private readonly MainViewModel _vm;
    private LogWindow? _logWindow;

    public MainWindow()
    {
        InitializeComponent();
        _vm = new MainViewModel();
        DataContext = _vm;

        _vm.OpenLogRequested += (_, _) => OpenLogWindow();
        _vm.OpenSettingsRequested += (_, _) => OpenSettingsWindow();

        // Двусторонний биндинг IsSelected на TreeViewItem не пробрасывает
        // выбранный элемент во ViewModel из коробки, делаем это руками.
        Loaded += async (_, _) =>
        {
            await _vm.InitializeAsync();
        };
        Closed += (_, _) =>
        {
            _logWindow?.Close();
            _vm.Dispose();
        };
    }

    private void OpenLogWindow()
    {
        if (_logWindow is null || !_logWindow.IsLoaded)
        {
            _logWindow = new LogWindow(_vm.Logger) { Owner = this };
            _logWindow.Show();
        }
        else
        {
            _logWindow.Activate();
        }
    }

    private void OpenSettingsWindow()
    {
        var dlg = new SettingsWindow(_vm.Settings) { Owner = this };
        dlg.ShowDialog();
    }

    private void TreeView_SelectedItemChanged(object sender, RoutedPropertyChangedEventArgs<object> e)
    {
        if (e.NewValue is OperationNodeViewModel n)
            _vm.SelectedNode = n;
    }
}
