using AwqatSalaat.Helpers;

namespace SimpleSalatReminder.Services;

/// <summary>
/// Built-in short notification sounds shipped under <c>Sounds/</c>.
/// Entries persist as relative paths in settings, so they stay back-compatible
/// with existing user settings (custom files remain plain paths).
/// </summary>
public static class NotificationSounds
{
    public sealed record Entry(string Key, string RelativePath);

    public static readonly Entry Custom = new("Custom", string.Empty);

    public static readonly IReadOnlyList<Entry> BuiltIn = new[]
    {
        new Entry("BirdsChirping", @"Sounds\birds_chirping.mp3"),
        new Entry("BirdTrill",     @"Sounds\notif_bird_trill.wav"),
        new Entry("SoftBell",      @"Sounds\notif_soft_bell.wav"),
        new Entry("DoubleDing",    @"Sounds\notif_double_ding.wav"),
        new Entry("GlassPing",     @"Sounds\notif_glass_ping.wav"),
        new Entry("AscendingChime",@"Sounds\notif_ascending_chime.wav"),
        new Entry("Marimba",       @"Sounds\notif_marimba.wav"),
        new Entry("ZenGong",       @"Sounds\notif_zen_gong.wav"),
        new Entry("WoodTaps",      @"Sounds\notif_wood_taps.wav"),
        new Entry("TwoTone",       @"Sounds\notif_two_tone.wav"),
        new Entry("GentleMelody",  @"Sounds\notif_gentle_melody.wav"),
    };

    public static string DisplayName(Entry entry, string? lang)
        => LocalizationService.Get($"Sound.{entry.Key}", lang);

    /// <summary>Matches a stored settings path against the built-in list (path-shape and case insensitive).</summary>
    public static Entry? FindByPath(string? storedPath)
    {
        if (string.IsNullOrWhiteSpace(storedPath))
            return null;

        foreach (var entry in BuiltIn)
        {
            if (string.Equals(entry.RelativePath, storedPath.Trim(), StringComparison.OrdinalIgnoreCase))
                return entry;
        }

        // Users who previously browsed to the shipped file as an absolute path.
        foreach (var entry in BuiltIn)
        {
            var absolute = FileHelper.AbsolutePath(entry.RelativePath);
            if (absolute is not null &&
                string.Equals(absolute, FileHelper.AbsolutePath(storedPath.Trim()), StringComparison.OrdinalIgnoreCase))
            {
                return entry;
            }
        }

        return null;
    }
}
