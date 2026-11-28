using AwqatSalaat.Helpers;
using System.IO;
using System.Windows.Media;

namespace SimpleSalatReminder.Services;

public sealed class AudioService : IDisposable
{
    private readonly MediaPlayer _player = new();
    private bool _loop;

    public bool IsPlaying { get; private set; }
    public string? CurrentTag { get; private set; }

    public event Action? StateChanged;

    public AudioService()
    {
        _player.MediaEnded += (_, _) =>
        {
            if (_loop)
            {
                _player.Position = TimeSpan.Zero;
                _player.Play();
            }
            else
            {
                Stop();
            }
        };
        _player.MediaFailed += (_, _) => Stop();
    }

    public bool Play(string? relativeOrAbsolutePath, string tag, bool loop = false)
    {
        Stop();

        if (string.IsNullOrWhiteSpace(relativeOrAbsolutePath))
            return false;

        var fullPath = FileHelper.AbsolutePath(relativeOrAbsolutePath);
        if (!File.Exists(fullPath))
            return false;

        _loop = loop;
        CurrentTag = tag;
        _player.Open(new Uri(fullPath));
        _player.Position = TimeSpan.Zero;
        _player.Play();
        IsPlaying = true;
        StateChanged?.Invoke();
        return true;
    }

    public void Stop()
    {
        if (!IsPlaying && CurrentTag is null)
            return;

        _loop = false;
        _player.Stop();
        _player.Close();
        IsPlaying = false;
        CurrentTag = null;
        StateChanged?.Invoke();
    }

    public void Dispose()
    {
        Stop();
        _player.Close();
    }
}
