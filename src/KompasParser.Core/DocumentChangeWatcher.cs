using System.Runtime.Versioning;

namespace KompasParser.Core;

/// <summary>
/// Простейший наблюдатель за сменой активного документа в КОМПАС-3D.
/// Опрашивает <see cref="KompasConnection"/> с заданным интервалом и
/// вызывает <see cref="ActiveDocumentChanged"/>, если документ сменился.
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class DocumentChangeWatcher : IDisposable
{
    private readonly KompasConnection _connection;
    private readonly ComLogger _logger;
    private readonly System.Threading.Timer _timer;
    private string? _lastSignature;
    private readonly TimeSpan _interval;
    private volatile bool _disposed;

    /// <summary>Сработает, когда сменился активный документ.</summary>
    public event EventHandler? ActiveDocumentChanged;

    public DocumentChangeWatcher(KompasConnection connection, ComLogger logger, TimeSpan? interval = null)
    {
        _connection = connection;
        _logger = logger;
        _interval = interval ?? TimeSpan.FromSeconds(2);
        _timer = new System.Threading.Timer(Tick, null, Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
    }

    public void Start() => _timer.Change(_interval, _interval);
    public void Stop() => _timer.Change(Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);

    private void Tick(object? state)
    {
        if (_disposed || !_connection.IsConnected) return;
        try
        {
            dynamic? doc = _connection.GetActiveDocument();
            string? signature;
            if (doc is null)
            {
                signature = null;
            }
            else
            {
                try
                {
                    string name = (string?)doc.Name ?? string.Empty;
                    string path = (string?)doc.Path ?? string.Empty;
                    signature = $"{path}|{name}";
                }
                catch { signature = null; }
                finally { Marshal2.SafeRelease(doc); }
            }

            if (!string.Equals(signature, _lastSignature, StringComparison.Ordinal))
            {
                _lastSignature = signature;
                if (signature is not null)
                {
                    _logger.Trace($"Сменился активный документ: {signature}");
                    ActiveDocumentChanged?.Invoke(this, EventArgs.Empty);
                }
            }
        }
        catch (Exception ex)
        {
            _logger.Warn("DocumentChangeWatcher: ошибка опроса.", ex);
        }
    }

    public void Dispose()
    {
        _disposed = true;
        _timer.Dispose();
    }
}
