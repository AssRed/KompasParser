using System.Collections.ObjectModel;
using System.Globalization;

namespace KompasParser.Core;

/// <summary>Уровень записи лога.</summary>
public enum LogLevel
{
    Trace,
    Info,
    Warn,
    Error,
}

/// <summary>Одна запись в журнале.</summary>
public sealed record LogEntry(DateTime Timestamp, LogLevel Level, string Message, string? Exception = null)
{
    public override string ToString() =>
        $"[{Timestamp.ToString("HH:mm:ss", CultureInfo.InvariantCulture)}] {Level,-5} {Message}" +
        (string.IsNullOrEmpty(Exception) ? string.Empty : Environment.NewLine + Exception);
}

/// <summary>
/// Простой in-memory логгер COM-операций. UI подписывается на коллекцию
/// <see cref="Entries"/> и отображает её в отдельном окне.
/// </summary>
public sealed class ComLogger
{
    private readonly object _sync = new();

    /// <summary>Все записи журнала (наблюдаемая коллекция).</summary>
    public ObservableCollection<LogEntry> Entries { get; } = new();

    /// <summary>Событие появления новой записи (для всплывающих уведомлений).</summary>
    public event EventHandler<LogEntry>? EntryAdded;

    /// <summary>Делегат, который вызывает действия в UI-потоке (пробрасывается из UI).</summary>
    public Action<Action>? UiInvoker { get; set; }

    public void Trace(string message) => Add(LogLevel.Trace, message, null);
    public void Info(string message) => Add(LogLevel.Info, message, null);
    public void Warn(string message, Exception? ex = null) => Add(LogLevel.Warn, message, ex);
    public void Error(string message, Exception? ex = null) => Add(LogLevel.Error, message, ex);

    public void Clear()
    {
        Action act = () => { lock (_sync) { Entries.Clear(); } };
        if (UiInvoker is not null) UiInvoker(act); else act();
    }

    private void Add(LogLevel level, string message, Exception? ex)
    {
        var entry = new LogEntry(DateTime.Now, level, message, ex?.ToString());
        Action act = () =>
        {
            lock (_sync)
            {
                Entries.Add(entry);
                // ограничиваем размер журнала, чтобы не утекать память
                while (Entries.Count > 5000) Entries.RemoveAt(0);
            }
        };
        if (UiInvoker is not null) UiInvoker(act); else act();
        EntryAdded?.Invoke(this, entry);
    }
}
