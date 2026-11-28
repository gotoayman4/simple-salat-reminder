using AwqatSalaat.Helpers;

namespace SimpleSalatReminder.Services;

/// <summary>
/// Built-in notification sounds shipped under <c>Sounds/</c>.
/// Entries persist as relative paths in settings, so they stay back-compatible
/// with existing user settings (custom files remain plain paths).
/// See Sounds/AUDIO-CREDITS.md for sources and licenses.
/// </summary>
public static class NotificationSounds
{
    public sealed record Entry(string Key, string RelativePath);

    public static readonly Entry Custom = new("Custom", string.Empty);

    public static readonly IReadOnlyList<Entry> BuiltIn = new[]
    {
        new Entry("QadQamatisSalah", @"Sounds\qad_qamatis_salah.mp3"),
        new Entry("BirdsChirping",   @"Sounds\birds_chirping.mp3"),
        new Entry("BirdsTrees",      @"Sounds\notif_birds_trees.mp3"),
        new Entry("BirdsJungle",     @"Sounds\notif_birds_jungle.mp3"),
        new Entry("BellPromise",     @"Sounds\notif_bell_promise.mp3"),
        new Entry("Bell",            @"Sounds\notif_bell.mp3"),
        new Entry("FluteMelody",     @"Sounds\notif_flute_melody.mp3"),
        new Entry("SoftFlute",       @"Sounds\notif_soft_flute.mp3"),
        new Entry("UpliftingFlute",  @"Sounds\notif_uplifting_flute.mp3"),
        new Entry("GentleFlute",     @"Sounds\notif_gentle_flute.mp3"),
        new Entry("RisingHarp",      @"Sounds\notif_rising_harp.mp3"),
        new Entry("MusicBox",        @"Sounds\notif_music_box.mp3"),
        new Entry("GreetingChime",   @"Sounds\notif_greeting_chime.mp3"),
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
