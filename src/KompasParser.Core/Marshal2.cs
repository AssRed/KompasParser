using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Runtime.Versioning;

namespace KompasParser.Core;

/// <summary>
/// Замена устаревшего <c>Marshal.GetActiveObject(string)</c>, которой
/// больше нет в .NET 5+. Класс получает уже запущенный COM-объект из таблицы
/// «Running Object Table» (ROT) по ProgID.
/// </summary>
/// <remarks>
/// Реализация целиком на нативных вызовах ole32. Ничего, кроме Windows,
/// поддерживать не нужно — это и есть условие задачи (КОМПАС-3D работает
/// только под Windows).
/// </remarks>
[SupportedOSPlatform("windows")]
public static class Marshal2
{
    [DllImport("ole32.dll")]
    private static extern int CreateBindCtx(uint reserved, out IBindCtx ppbc);

    [DllImport("ole32.dll")]
    private static extern int GetRunningObjectTable(uint reserved, out IRunningObjectTable pprot);

    [DllImport("ole32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern int CLSIDFromProgID([MarshalAs(UnmanagedType.LPWStr)] string lpszProgID, out Guid pclsid);

    /// <summary>
    /// Получает запущенный COM-объект по ProgID. Возвращает <c>null</c>, если
    /// в системе нет такого объекта (КОМПАС не запущен).
    /// </summary>
    /// <param name="progId">Например, <c>"KOMPAS.Application.7"</c>.</param>
    public static object? GetActiveObject(string progId)
    {
        if (string.IsNullOrWhiteSpace(progId))
            throw new ArgumentException("ProgID не может быть пустым", nameof(progId));

        int hr = CLSIDFromProgID(progId, out Guid clsid);
        if (hr != 0)
            return null;

        return GetActiveObject(clsid);
    }

    /// <summary>
    /// Получает запущенный COM-объект по CLSID.
    /// </summary>
    public static object? GetActiveObject(Guid clsid)
    {
        int hr = GetRunningObjectTable(0, out IRunningObjectTable rot);
        if (hr != 0 || rot is null)
            return null;

        try
        {
            rot.EnumRunning(out IEnumMoniker enumMoniker);
            enumMoniker.Reset();

            IMoniker[] monikers = new IMoniker[1];
            IntPtr fetched = IntPtr.Zero;
            string clsidString = clsid.ToString("B").ToUpperInvariant();

            while (enumMoniker.Next(1, monikers, fetched) == 0)
            {
                IMoniker moniker = monikers[0];
                try
                {
                    if (CreateBindCtx(0, out IBindCtx bindCtx) != 0 || bindCtx is null)
                        continue;

                    try
                    {
                        moniker.GetDisplayName(bindCtx, null!, out string displayName);
                        if (!string.IsNullOrEmpty(displayName) &&
                            displayName.IndexOf(clsidString, StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            rot.GetObject(moniker, out object? obj);
                            if (obj is not null)
                                return obj;
                        }
                    }
                    finally
                    {
                        Marshal.ReleaseComObject(bindCtx);
                    }
                }
                finally
                {
                    Marshal.ReleaseComObject(moniker);
                }
            }
        }
        finally
        {
            Marshal.ReleaseComObject(rot);
        }

        return null;
    }

    /// <summary>
    /// Создаёт новый экземпляр COM-объекта по ProgID
    /// (аналог <c>Activator.CreateInstance(Type.GetTypeFromProgID(...))</c>).
    /// </summary>
    public static object? CreateInstance(string progId)
    {
        Type? type = Type.GetTypeFromProgID(progId, throwOnError: false);
        if (type is null)
            return null;
        return Activator.CreateInstance(type);
    }

    /// <summary>
    /// Безопасно освобождает COM-объект, не выбрасывая исключений.
    /// </summary>
    public static void SafeRelease(object? comObject)
    {
        if (comObject is null) return;
        try
        {
            if (Marshal.IsComObject(comObject))
                Marshal.ReleaseComObject(comObject);
        }
        catch
        {
            // ignored — освобождение не должно ломать процесс
        }
    }
}
