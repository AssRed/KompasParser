using System.Globalization;
using System.Threading;
using System.Windows;
using System.Windows.Threading;

namespace KompasParser.UI;

/// <summary>
/// Точка входа WPF-приложения.
/// </summary>
public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        // Кириллица в форматах
        Thread.CurrentThread.CurrentUICulture = CultureInfo.GetCultureInfo("ru-RU");

        // Глобальная защита от unhandled-exceptions, чтобы не падать совсем
        DispatcherUnhandledException += OnDispatcherUnhandledException;
        AppDomain.CurrentDomain.UnhandledException += OnDomainUnhandled;

        base.OnStartup(e);
    }

    private static void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        MessageBox.Show("Необработанная ошибка: " + e.Exception.Message,
            "KompasParser", MessageBoxButton.OK, MessageBoxImage.Error);
        e.Handled = true;
    }

    private static void OnDomainUnhandled(object sender, UnhandledExceptionEventArgs e)
    {
        if (e.ExceptionObject is Exception ex)
        {
            MessageBox.Show("Критическая ошибка: " + ex.Message,
                "KompasParser", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}
