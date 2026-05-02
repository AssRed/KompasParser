using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace KompasParser.Core;

/// <summary>
/// Управляет жизненным циклом COM-соединения с приложением КОМПАС-3D.
/// Использует поздний биндинг (<c>dynamic</c>), чтобы не зависеть от
/// проприетарных interop-сборок ASCON и работать с любой версией API7.
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class KompasConnection : IDisposable
{
    /// <summary>Стандартный ProgID для COM-сервера КОМПАС-3D с API7.</summary>
    public const string DefaultProgId = "KOMPAS.Application.7";

    /// <summary>Альтернативные ProgID, которые тоже стоит попробовать.</summary>
    private static readonly string[] FallbackProgIds =
    {
        "KOMPAS.Application.7",
        "Kompas.Application.7",
    };

    private readonly ComLogger _logger;
    private dynamic? _application;

    public KompasConnection(ComLogger logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>Активный COM-объект приложения КОМПАС-3D (как <c>dynamic</c>).</summary>
    public dynamic? Application => _application;

    /// <summary>True, если уже есть активное соединение с КОМПАС-3D.</summary>
    public bool IsConnected => _application is not null;

    /// <summary>
    /// Подключиться к запущенному КОМПАС-3D или, если он не запущен и
    /// <paramref name="autoStart"/> = true, запустить новый экземпляр.
    /// </summary>
    /// <param name="progId">ProgID, по умолчанию <c>KOMPAS.Application.7</c>.</param>
    /// <param name="autoStart">Запускать ли новый экземпляр, если не найден активный.</param>
    /// <param name="makeVisible">Сделать ли окно КОМПАС видимым после старта.</param>
    /// <param name="kompasExePath">Путь к KOMPAS.exe для ручного запуска (если COM-регистрация не сработала).</param>
    public bool Connect(string? progId = null, bool autoStart = true, bool makeVisible = true, string? kompasExePath = null)
    {
        Disconnect();

        var progIdsToTry = string.IsNullOrWhiteSpace(progId)
            ? FallbackProgIds
            : new[] { progId };

        foreach (var pid in progIdsToTry)
        {
            try
            {
                _logger.Trace($"Поиск активного экземпляра КОМПАС-3D ({pid})...");
                _application = Marshal2.GetActiveObject(pid);
                if (_application is not null)
                {
                    _logger.Info($"Подключились к запущенному КОМПАС-3D ({pid}).");
                    
                    if (makeVisible) TrySetVisible(true);
                    return true;
                }
            }
            catch (Exception ex)
            {
                _logger.Warn($"Ошибка при подключении к {pid}: {ex.Message}", ex);
            }
        }

        if (!autoStart)
        {
            _logger.Warn("Активный экземпляр КОМПАС-3D не найден, autoStart=false.");
            return false;
        }

        // Создаём новый экземпляр
        foreach (var pid in progIdsToTry)
        {
            try
            {
                _logger.Trace($"Создание нового экземпляра COM ({pid})...");
                _application = Marshal2.CreateInstance(pid);
                if (_application is not null)
                {
                    _logger.Info($"Создан новый экземпляр КОМПАС-3D ({pid}).");
                    
                    if (makeVisible) TrySetVisible(true);
                    return true;
                }
            }
            catch (Exception ex)
            {
                _logger.Warn($"Не удалось создать COM-экземпляр {pid}: {ex.Message}", ex);
            }
        }

        // Последний шанс — запустить .exe вручную и попробовать ещё раз через паузу
        if (!string.IsNullOrWhiteSpace(kompasExePath) && File.Exists(kompasExePath))
        {
            try
            {
                _logger.Info($"Запуск КОМПАС вручную: {kompasExePath}");
                Process.Start(new ProcessStartInfo(kompasExePath) { UseShellExecute = true });
                Thread.Sleep(8000);
                foreach (var pid in progIdsToTry)
                {
                    _application = Marshal2.GetActiveObject(pid);
                    if (_application is not null)
                    {
                        _logger.Info($"Подключились к КОМПАС после ручного запуска ({pid}).");
                        
                        if (makeVisible) TrySetVisible(true);
                        return true;
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.Error($"Не удалось запустить {kompasExePath}: {ex.Message}", ex);
            }
        }

        _logger.Error("Не удалось подключиться к КОМПАС-3D ни одним из способов.");
        return false;
    }

    /// <summary>Возвращает версию КОМПАС-3D в виде строки (например, "21.0.0").</summary>
    public string? GetVersion()
    {
        if (_application is null) return null;
        try
        {
            // У IApplication есть свойство ApplicationVersion / Version
            dynamic app = _application;
            return SafeReadString(() => (object?)app.ApplicationVersion)
                ?? SafeReadString(() => (object?)app.Version)
                ?? SafeReadString(() => (object?)app.FullName);
        }
        catch (Exception ex)
        {
            _logger.Warn("Не удалось прочитать версию КОМПАС.", ex);
            return null;
        }
    }

    /// <summary>Возвращает активный документ или null.</summary>
    public dynamic? GetActiveDocument()
    {
        if (_application is null) return null;
        try
        {
            dynamic app = _application;
            return app.ActiveDocument;
        }
        catch (Exception ex)
        {
            _logger.Warn("Не удалось получить ActiveDocument.", ex);
            return null;
        }
    }

    /// <summary>Сделать окно КОМПАС видимым/скрытым.</summary>
    public void TrySetVisible(bool visible)
    {
        if (_application is null) return;
        try { dynamic app = _application; app.Visible = visible; } catch { /* ignored */ }
    }

    /// <summary>Закрыть соединение. Если процесс был запущен нами — попытаться завершить.</summary>
    public void Disconnect()
    {
        if (_application is null) return;
        try
        {
            // НЕ закрываем КОМПАС, даже если запускали сами:
            // пользователь может работать в нём дальше. Просто отпускаем COM.
            Marshal2.SafeRelease(_application);
        }
        catch (Exception ex)
        {
            _logger.Warn("Ошибка при отключении.", ex);
        }
        finally
        {
            _application = null;
            
        }
    }

    public void Dispose() => Disconnect();

    private static string? SafeReadString(Func<object?> reader)
    {
        try
        {
            var v = reader();
            return v?.ToString();
        }
        catch { return null; }
    }
}
