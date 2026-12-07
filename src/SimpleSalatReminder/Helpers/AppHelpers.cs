using AwqatSalaat.Helpers;
using Microsoft.Win32;
using SimpleSalatReminder.Models;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;

namespace SimpleSalatReminder.Helpers;

public static class AppHelpers
{
    private const int GWL_STYLE = -16;
    private const int GWL_EXSTYLE = -20;
    private const int WS_CAPTION = 0x00C00000;
    private const int WS_EX_TOPMOST = 0x00000008;
    private const int WS_EX_TOOLWINDOW = 0x00000080;
    private const int DWMWA_EXTENDED_FRAME_BOUNDS = 9;
    private const int DWMWA_CLOAKED = 14;
    private const uint SWP_NOSIZE = 0x0001;
    private const uint SWP_NOMOVE = 0x0002;
    private const uint SWP_NOACTIVATE = 0x0010;
    private const uint SWP_NOOWNERZORDER = 0x0200;
    private const int QUNS_RUNNING_D3D_FULL_SCREEN = 3;
    private const int QUNS_PRESENTATION_MODE = 4;
    private static readonly IntPtr HWND_TOPMOST = new(-1);

    [DllImport("user32.dll")]
    private static extern int GetWindowLong(IntPtr hWnd, int nIndex);

    [DllImport("user32.dll")]
    private static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);

    [DllImport("user32.dll")]
    private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    private static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

    [DllImport("user32.dll")]
    private static extern bool IsZoomed(IntPtr hWnd);

    [DllImport("user32.dll", CharSet = CharSet.Auto)]
    private static extern int GetClassName(IntPtr hWnd, System.Text.StringBuilder lpClassName, int nMaxCount);

    [DllImport("dwmapi.dll")]
    private static extern int DwmGetWindowAttribute(IntPtr hwnd, int dwAttribute, out RECT pvAttribute, int cbAttribute);

    [DllImport("dwmapi.dll")]
    private static extern int DwmGetWindowAttribute(IntPtr hwnd, int dwAttribute, out int pvAttribute, int cbAttribute);

    [DllImport("shell32.dll")]
    private static extern int SHQueryUserNotificationState(out int pquns);

    [StructLayout(LayoutKind.Sequential)]
    private struct RECT { public int Left, Top, Right, Bottom; }

    public static void HideFromAltTab(Window window)
    {
        var hwnd = new WindowInteropHelper(window).Handle;
        if (hwnd == IntPtr.Zero) return;
        var exStyle = GetWindowLong(hwnd, GWL_EXSTYLE);
        SetWindowLong(hwnd, GWL_EXSTYLE, exStyle | WS_EX_TOOLWINDOW);
    }

    /// <summary>
    /// Restores Win32 WS_EX_TOPMOST without activating the window when Windows or
    /// another topmost/fullscreen window has stripped it from the HWND.
    /// </summary>
    public static void EnsureTopmostNoActivate(Window window, bool force = false)
    {
        var hwnd = new WindowInteropHelper(window).Handle;
        if (hwnd == IntPtr.Zero) return;

        var isTopmost = (GetWindowLong(hwnd, GWL_EXSTYLE) & WS_EX_TOPMOST) != 0;
        if (!force && isTopmost) return;

        SetWindowPos(hwnd, HWND_TOPMOST, 0, 0, 0, 0,
            SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE | SWP_NOOWNERZORDER);
    }

    public static bool IsSystemDarkTheme()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            var val = key?.GetValue("AppsUseLightTheme");
            return val is int i && i == 0;
        }
        catch
        {
            return true;
        }
    }

    public static bool ResolveIsDark(AppThemeMode mode) => mode switch
    {
        AppThemeMode.Dark => true,
        AppThemeMode.Light => false,
        _ => IsSystemDarkTheme()
    };

    public static System.Windows.Media.Color ParseColor(string? hex, System.Windows.Media.Color fallback)
    {
        try
        {
            if (!string.IsNullOrWhiteSpace(hex) && System.Windows.Media.ColorConverter.ConvertFromString(hex) is System.Windows.Media.Color c)
                return c;
        }
        catch { }
        return fallback;
    }

    public static string FormatCountdown(TimeSpan ts, bool showSeconds)
    {
        if (ts < TimeSpan.Zero) ts = TimeSpan.Zero;
        return showSeconds
            ? $"{(int)ts.TotalHours:00}:{ts.Minutes:00}:{ts.Seconds:00}"
            : $"{(int)ts.TotalHours:00}:{ts.Minutes:00}";
    }

    public static string FormatTime(DateTime dt, AppSettings settings)
    {
        var culture = LocaleManager.Default.CurrentCulture ?? CultureInfo.CurrentCulture;
        return string.IsNullOrWhiteSpace(settings.ShortTimePattern)
            ? dt.ToString("t", culture)
            : dt.ToString(settings.ShortTimePattern, culture);
    }

    /// <summary>The running app version (for example 0.2.5).</summary>
    public static string GetAppVersion()
    {
        // The app's own assembly, not the entry assembly: a host may differ from the app.
        var ver = typeof(AppHelpers).Assembly.GetName().Version;
        return ver is null ? "?" : $"{ver.Major}.{ver.Minor}.{ver.Build}";
    }

    public static bool IsForegroundAppFullscreen()
    {
        try
        {
            if (SHQueryUserNotificationState(out var qstate) == 0
                && qstate is QUNS_RUNNING_D3D_FULL_SCREEN or QUNS_PRESENTATION_MODE)
            {
                return true;
            }

            var fg = GetForegroundWindow();
            if (fg == IntPtr.Zero) return false;

            var sb = new System.Text.StringBuilder(128);
            GetClassName(fg, sb, sb.Capacity);
            var cls = sb.ToString();
            if (cls is "Progman" or "WorkerW" or "Shell_TrayWnd" or "Shell_SecondaryTrayWnd")
                return false;

            if (DwmGetWindowAttribute(fg, DWMWA_CLOAKED, out int cloaked, sizeof(int)) == 0 && cloaked != 0)
                return false;

            RECT r;
            if (DwmGetWindowAttribute(fg, DWMWA_EXTENDED_FRAME_BOUNDS, out r, Marshal.SizeOf<RECT>()) != 0
                && !GetWindowRect(fg, out r))
            {
                return false;
            }

            var isMaximizedWithCaption = IsZoomed(fg) && (GetWindowLong(fg, GWL_STYLE) & WS_CAPTION) == WS_CAPTION;
            var screen = System.Windows.Forms.Screen.FromHandle(fg).Bounds;
            return IsFullscreenBounds(
                r.Left, r.Top, r.Right, r.Bottom,
                screen.Left, screen.Top, screen.Right, screen.Bottom,
                isMaximizedWithCaption);
        }
        catch
        {
            return false;
        }
    }

    internal static bool IsFullscreenBounds(
        int left, int top, int right, int bottom,
        int screenLeft, int screenTop, int screenRight, int screenBottom,
        bool isMaximizedWithCaption)
    {
        if (isMaximizedWithCaption) return false;
        return left <= screenLeft && top <= screenTop && right >= screenRight && bottom >= screenBottom;
    }
}
