using System.Collections.ObjectModel;
using System.IO;
using System.Reflection;
using System.Runtime.Versioning;
using System.Threading;
using System.Windows;
using KompasParser.Core;
using KompasParser.Models;
using Microsoft.Win32;

namespace KompasParser.UI.ViewModels;

/// <summary>
/// Главный ViewModel — оркестратор: соединение, парсинг, обновление,
/// фильтры, поиск, сохранение в JSON/Excel, журнал.
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class MainViewModel : ViewModelBase, IDisposable
{
    private readonly ComLogger _logger = new();
    private readonly KompasParserService _service;
    private DocumentChangeWatcher? _watcher;
    private CancellationTokenSource? _cts;

    private string _statusText = "Готово";
    private double _progressValue;
    private bool _progressIndeterminate;
    private bool _isBusy;
    private OperationNodeViewModel? _selectedNode;
    private string _searchText = string.Empty;
    private OperationKind? _filterKind;
    private bool _showSuppressed = true;
    private bool _showVisibleOnly;
    private DocumentDto? _document;
    private string _windowTitle = $"KompasParser  ·  v{Assembly.GetExecutingAssembly().GetName().Version?.ToString(3) ?? "1.0.0"}";

    public MainViewModel()
    {
        Settings = AppSettings.Load();
        _logger.UiInvoker = action => Application.Current?.Dispatcher.Invoke(action);
        _service = new KompasParserService(_logger);

        ParseCommand = new RelayCommand(async () => await ParseAsync(), () => !IsBusy);
        RefreshCommand = new RelayCommand(async () => await ParseAsync(), () => !IsBusy);
        SaveJsonCommand = new RelayCommand(SaveJson, () => Document is not null && !IsBusy);
        ExportExcelCommand = new RelayCommand(ExportExcel, () => Document is not null && !IsBusy);
        OpenLogCommand = new RelayCommand(() => OpenLogRequested?.Invoke(this, EventArgs.Empty));
        OpenSettingsCommand = new RelayCommand(() => OpenSettingsRequested?.Invoke(this, EventArgs.Empty));
        ClearFiltersCommand = new RelayCommand(() =>
        {
            SearchText = string.Empty;
            FilterKind = null;
            ShowSuppressed = true;
            ShowVisibleOnly = false;
        });

        FilterKinds = new ObservableCollection<OperationKind?>(
            new OperationKind?[] { null }.Concat(
                Enum.GetValues<OperationKind>().Cast<OperationKind?>()));

        Roots = new ObservableCollection<OperationNodeViewModel>();
    }

    /// <summary>Событие: пользователь хочет открыть журнал.</summary>
    public event EventHandler? OpenLogRequested;

    /// <summary>Событие: пользователь хочет открыть настройки.</summary>
    public event EventHandler? OpenSettingsRequested;

    public ComLogger Logger => _logger;
    public AppSettings Settings { get; }

    public ObservableCollection<OperationNodeViewModel> Roots { get; }
    public ObservableCollection<OperationKind?> FilterKinds { get; }

    public RelayCommand ParseCommand { get; }
    public RelayCommand RefreshCommand { get; }
    public RelayCommand SaveJsonCommand { get; }
    public RelayCommand ExportExcelCommand { get; }
    public RelayCommand OpenLogCommand { get; }
    public RelayCommand OpenSettingsCommand { get; }
    public RelayCommand ClearFiltersCommand { get; }

    public string WindowTitle
    {
        get => _windowTitle;
        set => SetProperty(ref _windowTitle, value);
    }

    public string StatusText
    {
        get => _statusText;
        set => SetProperty(ref _statusText, value);
    }

    public double ProgressValue
    {
        get => _progressValue;
        set => SetProperty(ref _progressValue, value);
    }

    public bool ProgressIndeterminate
    {
        get => _progressIndeterminate;
        set => SetProperty(ref _progressIndeterminate, value);
    }

    public bool IsBusy
    {
        get => _isBusy;
        set
        {
            if (SetProperty(ref _isBusy, value))
            {
                ParseCommand.RaiseCanExecuteChanged();
                RefreshCommand.RaiseCanExecuteChanged();
                SaveJsonCommand.RaiseCanExecuteChanged();
                ExportExcelCommand.RaiseCanExecuteChanged();
            }
        }
    }

    public OperationNodeViewModel? SelectedNode
    {
        get => _selectedNode;
        set => SetProperty(ref _selectedNode, value);
    }

    public string SearchText
    {
        get => _searchText;
        set { if (SetProperty(ref _searchText, value)) ApplyFilters(); }
    }

    public OperationKind? FilterKind
    {
        get => _filterKind;
        set { if (SetProperty(ref _filterKind, value)) ApplyFilters(); }
    }

    public bool ShowSuppressed
    {
        get => _showSuppressed;
        set { if (SetProperty(ref _showSuppressed, value)) ApplyFilters(); }
    }

    public bool ShowVisibleOnly
    {
        get => _showVisibleOnly;
        set { if (SetProperty(ref _showVisibleOnly, value)) ApplyFilters(); }
    }

    public DocumentDto? Document
    {
        get => _document;
        private set
        {
            if (SetProperty(ref _document, value))
            {
                OnPropertyChanged(nameof(DocumentSummary));
                SaveJsonCommand.RaiseCanExecuteChanged();
                ExportExcelCommand.RaiseCanExecuteChanged();
            }
        }
    }

    public string DocumentSummary => Document is null
        ? "Документ не загружен"
        : $"{Document.FileName}  ·  {Document.OperationsCount} операций  ·  {Document.SketchesCount} эскизов  ·  KOMPAS {Document.KompasVersion ?? "—"}";

    public async Task InitializeAsync()
    {
        _logger.Info("Старт KompasParser.");
        try
        {
            // Подключение в фоне, чтобы не подвешивать UI
            await Task.Run(() => _service.Connect(
                autoStart: Settings.AutoStartKompas,
                kompasExePath: Settings.KompasExePath));

            if (_service.Connection.IsConnected)
            {
                StatusText = $"Подключено к КОМПАС-3D ({_service.Connection.GetVersion() ?? "?"})";
                _service.Connection.TrySetVisible(Settings.MakeKompasVisible);
                StartDocumentWatcher();
            }
            else
            {
                StatusText = "КОМПАС-3D не запущен. Нажмите «Парсить», чтобы попробовать ещё раз.";
            }
        }
        catch (Exception ex)
        {
            _logger.Error("Ошибка инициализации.", ex);
            StatusText = "Ошибка инициализации: " + ex.Message;
        }
    }

    private void StartDocumentWatcher()
    {
        if (!Settings.AutoRefreshOnDocumentChange) return;
        _watcher?.Dispose();
        _watcher = new DocumentChangeWatcher(_service.Connection, _logger);
        _watcher.ActiveDocumentChanged += async (_, _) =>
        {
            try
            {
                if (Application.Current?.Dispatcher is { } d)
                    await d.InvokeAsync(async () =>
                    {
                        if (!IsBusy) await ParseAsync();
                    });
            }
            catch (Exception ex)
            {
                _logger.Warn("Ошибка автоповторного парсинга.", ex);
            }
        };
        _watcher.Start();
    }

    private async Task ParseAsync()
    {
        if (IsBusy) return;
        IsBusy = true;
        ProgressIndeterminate = true;
        ProgressValue = 0;
        StatusText = "Парсинг...";
        _cts?.Cancel();
        _cts = new CancellationTokenSource();

        try
        {
            if (!_service.Connection.IsConnected)
                _service.Connect(autoStart: Settings.AutoStartKompas, kompasExePath: Settings.KompasExePath);

            var progress = new Progress<ParseProgress>(p =>
            {
                StatusText = p.Status;
                if (p.Percent is { } pct)
                {
                    ProgressIndeterminate = false;
                    ProgressValue = pct;
                }
            });

            var dto = await Task.Run(() =>
                _service.ParseActiveDocument(progress, _cts.Token), _cts.Token);

            if (dto is null)
            {
                StatusText = "Активный документ не найден. Откройте деталь в КОМПАС и попробуйте снова.";
                Document = null;
                Roots.Clear();
                return;
            }

            Document = dto;
            Roots.Clear();
            foreach (var root in dto.Root)
                Roots.Add(new OperationNodeViewModel(root));
            ApplyFilters();

            WindowTitle = $"KompasParser  ·  {dto.FileName}  ·  v{Assembly.GetExecutingAssembly().GetName().Version?.ToString(3) ?? "1.0.0"}";
            StatusText = $"Готово. Операций: {dto.OperationsCount}, эскизов: {dto.SketchesCount}.";
        }
        catch (OperationCanceledException)
        {
            StatusText = "Отменено.";
        }
        catch (Exception ex)
        {
            _logger.Error("Ошибка парсинга.", ex);
            StatusText = "Ошибка: " + ex.Message;
        }
        finally
        {
            ProgressIndeterminate = false;
            ProgressValue = 0;
            IsBusy = false;
        }
    }

    private void SaveJson()
    {
        if (Document is null) return;

        var dlg = new SaveFileDialog
        {
            Title = "Сохранить результат в JSON",
            Filter = "JSON-файл (*.json)|*.json",
            FileName = string.IsNullOrWhiteSpace(Settings.DefaultJsonPath)
                ? Path.ChangeExtension(Document.FileName, ".json")
                : Path.GetFileName(Settings.DefaultJsonPath),
            InitialDirectory = string.IsNullOrWhiteSpace(Settings.DefaultJsonPath)
                ? null
                : Path.GetDirectoryName(Settings.DefaultJsonPath),
        };
        if (dlg.ShowDialog() != true) return;

        try
        {
            _service.SaveJsonAsync(Document, dlg.FileName).GetAwaiter().GetResult();
            Settings.DefaultJsonPath = dlg.FileName;
            Settings.Save();
            StatusText = "JSON сохранён: " + dlg.FileName;
        }
        catch (Exception ex)
        {
            _logger.Error("Ошибка сохранения JSON.", ex);
            MessageBox.Show("Не удалось сохранить JSON: " + ex.Message,
                "KompasParser", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void ExportExcel()
    {
        if (Document is null) return;

        var dlg = new SaveFileDialog
        {
            Title = "Экспорт операций в Excel",
            Filter = "Excel (*.xlsx)|*.xlsx",
            FileName = string.IsNullOrWhiteSpace(Settings.DefaultExcelPath)
                ? Path.ChangeExtension(Document.FileName, ".xlsx")
                : Path.GetFileName(Settings.DefaultExcelPath),
            InitialDirectory = string.IsNullOrWhiteSpace(Settings.DefaultExcelPath)
                ? null
                : Path.GetDirectoryName(Settings.DefaultExcelPath),
        };
        if (dlg.ShowDialog() != true) return;

        try
        {
            _service.ExportExcel(Document, dlg.FileName);
            Settings.DefaultExcelPath = dlg.FileName;
            Settings.Save();
            StatusText = "Excel сохранён: " + dlg.FileName;
        }
        catch (Exception ex)
        {
            _logger.Error("Ошибка экспорта в Excel.", ex);
            MessageBox.Show("Не удалось сохранить Excel: " + ex.Message,
                "KompasParser", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    /// <summary>Применить текущие фильтры/поиск к дереву.</summary>
    public void ApplyFilters()
    {
        foreach (var root in Roots)
            ApplyFiltersRec(root);
    }

    private bool ApplyFiltersRec(OperationNodeViewModel node)
    {
        bool selfMatch = MatchesFilter(node);
        bool anyChild = false;
        foreach (var c in node.Children)
            anyChild |= ApplyFiltersRec(c);

        node.IsVisibleInTree = selfMatch || anyChild;
        if (selfMatch && !anyChild) node.IsExpanded = false;
        if (anyChild) node.IsExpanded = true;
        return node.IsVisibleInTree;
    }

    private bool MatchesFilter(OperationNodeViewModel n)
    {
        if (FilterKind is { } k && n.Kind != k) return false;
        if (!ShowSuppressed && n.IsSuppressed) return false;
        if (ShowVisibleOnly && !n.IsVisible) return false;
        if (!string.IsNullOrWhiteSpace(SearchText))
        {
            return n.Name.Contains(SearchText, StringComparison.OrdinalIgnoreCase) ||
                   n.TypeName.Contains(SearchText, StringComparison.OrdinalIgnoreCase);
        }
        return true;
    }

    public void Dispose()
    {
        _cts?.Cancel();
        _watcher?.Dispose();
        _service.Dispose();
    }
}
