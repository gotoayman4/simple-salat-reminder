using SimpleSalatReminder.Helpers;
using SimpleSalatReminder.Models;
using SimpleSalatReminder.Services;
using SimpleSalatReminder.Views;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using Xunit;

namespace SimpleSalatReminder.Tests;

public class MiniPillHardeningTests
{
    private const int GWL_EXSTYLE = -20;
    private const int WS_EX_TOPMOST = 0x00000008;
    private static readonly IntPtr HWND_NOTOPMOST = new(-2);
    private const uint SWP_NOSIZE = 0x0001;
    private const uint SWP_NOMOVE = 0x0002;
    private const uint SWP_NOACTIVATE = 0x0010;

    [DllImport("user32.dll")]
    private static extern int GetWindowLong(IntPtr hWnd, int nIndex);

    [DllImport("user32.dll")]
    private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

    [Fact]
    public void IsFullscreenBounds_IgnoresMaximizedWindowWithCaption_DetectsBorderlessFullscreen()
    {
        // Maximized desktop app on auto-hide taskbar or secondary monitor without taskbar
        Assert.False(AppHelpers.IsFullscreenBounds(
            0, 0, 1920, 1080,
            0, 0, 1920, 1080,
            isMaximizedWithCaption: true));

        // Borderless fullscreen (e.g. F11 video / game)
        Assert.True(AppHelpers.IsFullscreenBounds(
            0, 0, 1920, 1080,
            0, 0, 1920, 1080,
            isMaximizedWithCaption: false));

        // Normal windowed app smaller than screen
        Assert.False(AppHelpers.IsFullscreenBounds(
            100, 100, 1200, 800,
            0, 0, 1920, 1080,
            isMaximizedWithCaption: false));
    }

    [Fact]
    public void NeedsVirtualScreenRescue_DetectsOffScreenAndPreservesSecondaryMonitor()
    {
        // Pill dragged to a connected secondary monitor (virtual screen 0..3840)
        Assert.False(MiniPillWindow.NeedsVirtualScreenRescue(
            left: 2500, top: 600, width: 150, height: 48,
            vLeft: 0, vTop: 0, vWidth: 3840, vHeight: 1080));

        // Secondary monitor disconnected -> virtual screen shrank to 0..1920
        Assert.True(MiniPillWindow.NeedsVirtualScreenRescue(
            left: 2500, top: 600, width: 150, height: 48,
            vLeft: 0, vTop: 0, vWidth: 1920, vHeight: 1080));

        // NaN coordinate
        Assert.True(MiniPillWindow.NeedsVirtualScreenRescue(
            left: double.NaN, top: 100, width: 150, height: 48,
            vLeft: 0, vTop: 0, vWidth: 1920, vHeight: 1080));
    }

    [Fact]
    public void MiniPillWindow_RecoversTopmostAndMinimizedState_AndBlocksAccidentalClose()
    {
        var failure = Run_STA(() =>
        {
            using var controller = new AppController();
            controller.Settings.Appearance.ViewMode = FixedViewMode.TrayAndMiniPill;
            controller.Settings.Appearance.AutoHideInFullscreen = false;

            var pill = new MiniPillWindow(controller)
            {
                Opacity = 0.01
            };
            Assert.False(pill.ShowActivated);

            pill.RefreshView(new ReminderSnapshot());
            var hwnd = new WindowInteropHelper(pill).Handle;
            Assert.NotEqual(IntPtr.Zero, hwnd);
            Assert.True((GetWindowLong(hwnd, GWL_EXSTYLE) & WS_EX_TOPMOST) != 0);

            // Simulate accidental Alt+F4 close: must be cancelled so RefreshView never crashes on a closed Window
            pill.Close();
            Assert.True(pill.IsVisible);

            // Simulate Win32 stripping WS_EX_TOPMOST + minimizing the window
            SetWindowPos(hwnd, HWND_NOTOPMOST, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE);
            Assert.True((GetWindowLong(hwnd, GWL_EXSTYLE) & WS_EX_TOPMOST) == 0);
            pill.WindowState = WindowState.Minimized;

            // Next 1-second tick restores both WindowState and WS_EX_TOPMOST
            pill.RefreshView(new ReminderSnapshot());
            Assert.Equal(WindowState.Normal, pill.WindowState);
            Assert.True((GetWindowLong(hwnd, GWL_EXSTYLE) & WS_EX_TOPMOST) != 0);

            pill.AllowClose();
            pill.Close();
        });

        if (failure is not null) throw failure;
    }

    private static Exception? Run_STA(Action action)
    {
        Exception? captured = null;
        var thread = new Thread(() =>
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                captured = ex;
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        return captured;
    }
}
