using SimpleSalatReminder.Models;
using SimpleSalatReminder.Services;
using Xunit;

namespace SimpleSalatReminder.Tests;

/// <summary>
/// Settings saved by older builds must be repaired on load: the Iqamah sound
/// default migrates once to "Qad Qamatis-Salah", shipped-but-retired sound
/// paths reset to their section default, and genuine external files survive.
/// </summary>
public class SettingsStoreNormalizationTests
{
    [Fact]
    public void LegacyIqamahDefault_MigratesToQadQamatisSalah_ExactlyOnce()
    {
        var s = new AppSettings { IqamahSoundFile = @"Sounds\birds_chirping.mp3" };

        SettingsStore.NormalizeSoundPaths(s);

        Assert.Equal(AppSettings.DefaultIqamahSoundFile, s.IqamahSoundFile);
        Assert.True(s.IqamahSoundDefaultMigrated);

        // After the flag persists, a deliberate re-pick of Birds must survive load
        var rePick = new AppSettings
        {
            IqamahSoundFile = @"Sounds\birds_chirping.mp3",
            IqamahSoundDefaultMigrated = true
        };
        SettingsStore.NormalizeSoundPaths(rePick);
        Assert.Equal(@"Sounds\birds_chirping.mp3", rePick.IqamahSoundFile);
    }

    [Fact]
    public void RetiredShippedSounds_ResetToSectionDefaults()
    {
        var shippedRoot = AwqatSalaat.Helpers.FileHelper.AbsolutePath(@"Sounds");
        Assert.NotNull(shippedRoot);

        var s = new AppSettings
        {
            IqamahSoundDefaultMigrated = true,
            // Shipped by an intermediate build, since deleted from the catalog
            PreAdhanSoundFile = @"Sounds\notif_gentle_melody.wav",
            // Absolute-path form of another retired shipped asset
            IqamahSoundFile = System.IO.Path.Combine(shippedRoot, "kholafa_allahu_akbar.wav"),
        };

        SettingsStore.NormalizeSoundPaths(s);

        Assert.Equal(AppSettings.DefaultPreAdhanSoundFile, s.PreAdhanSoundFile);
        Assert.Equal(AppSettings.DefaultIqamahSoundFile, s.IqamahSoundFile);
    }

    [Fact]
    public void ExternalCustomFiles_AreNeverTouched()
    {
        const string custom = @"C:\My Sounds\my_iqamah.mp3";
        var s = new AppSettings
        {
            IqamahSoundDefaultMigrated = true,
            PreAdhanSoundFile = AppSettings.DefaultPreAdhanSoundFile,
            IqamahSoundFile = custom,
        };

        SettingsStore.NormalizeSoundPaths(s);

        Assert.Equal(custom, s.IqamahSoundFile);
    }

    [Fact]
    public void ValidBuiltInPaths_AreKeptAsStored()
    {
        var s = new AppSettings
        {
            IqamahSoundDefaultMigrated = true,
            PreAdhanSoundFile = @"Sounds\notif_bell.mp3",
            IqamahSoundFile = @"Sounds\qad_qamatis_salah.mp3",
        };

        SettingsStore.NormalizeSoundPaths(s);

        Assert.Equal(@"Sounds\notif_bell.mp3", s.PreAdhanSoundFile);
        Assert.Equal(@"Sounds\qad_qamatis_salah.mp3", s.IqamahSoundFile);
    }
}
