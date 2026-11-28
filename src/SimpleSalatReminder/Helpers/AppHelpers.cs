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
    private const int GWL_EXSTYLE = -20;
    private const int WS_EX_TOOLWINDOW = 0x00000080;

    [DllImport("user32.dll")]
    private static extern int GetWindowLong(IntPtr hWnd, int nIndex);

    [DllImport("user32.dll")]
    private static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    private static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

    [DllImport("user32.dll", CharSet = CharSet.Auto)]
    private static extern int GetClassName(IntPtr hWnd, System.Text.StringBuilder lpClassName, int nMaxCount);

    [StructLayout(LayoutKind.Sequential)]
    private struct RECT { public int Left, Top, Right, Bottom; }

    public static void HideFromAltTab(Window window)
    {
        var hwnd = new WindowInteropHelper(window).Handle;
        if (hwnd == IntPtr.Zero) return;
        var exStyle = GetWindowLong(hwnd, GWL_EXSTYLE);
        SetWindowLong(hwnd, GWL_EXSTYLE, exStyle | WS_EX_TOOLWINDOW);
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

    public static bool IsForegroundAppFullscreen()
    {
        try
        {
            var fg = GetForegroundWindow();
            if (fg == IntPtr.Zero) return false;

            var sb = new System.Text.StringBuilder(128);
            GetClassName(fg, sb, sb.Capacity);
            var cls = sb.ToString();
            if (cls is "Progman" or "WorkerW" or "Shell_TrayWnd" or "Shell_SecondaryTrayWnd")
                return false;

            if (!GetWindowRect(fg, out var r)) return false;
            var screen = System.Windows.Forms.Screen.FromHandle(fg).Bounds;
            return r.Left <= screen.Left && r.Top <= screen.Top && r.Right >= screen.Right && r.Bottom >= screen.Bottom;
        }
        catch
        {
            return false;
        }
    }
}
