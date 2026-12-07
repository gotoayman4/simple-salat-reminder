using Microsoft.Toolkit.Uwp.Notifications;

namespace SimpleSalatReminder.Services;

public static class ToastService
{
    private static bool _initialized;

    public static event Action? ShowPanelRequested;
    public static event Action? StopSoundRequested;
    public static event Action? DismissRequested;

    public static void Init()
    {
        if (_initialized) return;
        _initialized = true;

        // The toast shell delivers activations through a COM callback on a thread-pool (MTA) thread,
        // never the WPF UI thread. Subscribers own UI-thread state (MediaPlayer, reminder engine,
        // windows), so the activation has to be marshaled onto the UI dispatcher before it is handled.
        // Init() runs on the UI thread, so the current dispatcher is the one that owns that state.
        var dispatcher = System.Windows.Application.Current?.Dispatcher
            ?? System.Windows.Threading.Dispatcher.CurrentDispatcher;

        try
        {
            ToastNotificationManagerCompat.OnActivated += toastArgs =>
            {
                if (dispatcher is null || dispatcher.CheckAccess())
                {
                    HandleActivation(toastArgs.Argument);
                    return;
                }

                dispatcher.Invoke(() => HandleActivation(toastArgs.Argument));
            };
        }
        catch
        {
            // Toast activation is best-effort on unpackaged desktops
        }
    }

    private static void HandleActivation(string argument)
    {
        var args = ToastArguments.Parse(argument);
        if (!args.TryGetValue("action", out var action))
        {
            ShowPanelRequested?.Invoke();
            return;
        }

        switch (action)
        {
            case "stop_sound":
                StopSoundRequested?.Invoke();
                break;
            case "dismiss":
                DismissRequested?.Invoke();
                break;
            default:
                ShowPanelRequested?.Invoke();
                break;
        }
    }

    public static void Show(string title, string body, bool showStopSoundButton, bool showDismissButton = true)
    {
        try
        {
            var builder = new ToastContentBuilder()
                .AddArgument("action", "open")
                .AddText(title)
                .AddText(body);

            if (showDismissButton)
            {
                builder.AddButton(new ToastButton()
                    .SetContent("Dismiss")
                    .AddArgument("action", "dismiss")
                    .SetBackgroundActivation());
            }

            if (showStopSoundButton)
            {
                builder.AddButton(new ToastButton()
                    .SetContent("Stop Sound")
                    .AddArgument("action", "stop_sound")
                    .SetBackgroundActivation());
            }

            builder.Show();
        }
        catch
        {
            // Never crash on toast failures
        }
    }

    public static void Cleanup()
    {
        try
        {
            ToastNotificationManagerCompat.Uninstall();
        }
        catch
        {
        }
    }
}
