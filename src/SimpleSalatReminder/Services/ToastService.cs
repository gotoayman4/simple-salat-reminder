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

        try
        {
            ToastNotificationManagerCompat.OnActivated += toastArgs =>
            {
                var args = ToastArguments.Parse(toastArgs.Argument);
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
            };
        }
        catch
        {
            // Toast activation is best-effort on unpackaged desktops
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
