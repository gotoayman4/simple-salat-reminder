# Changelog

All notable changes to Simple Salat Reminder are documented here. Format follows
[Keep a Changelog](https://keepachangelog.com); versions follow SemVer. The release
workflow refuses to publish a version that has no entry here, and a version is
never reused once released.

## [0.2.2] - 2026-11-29

### Added
- Ten built-in notification sounds (real 5–10 second clips) plus test/stop buttons for every sound in Settings.
- "Allahu Akbar (short)" and "قد قامت الصلاة" clips for the Adhan and Iqamah sections.
- Three real doubled-takbir Adhan recordings (الله أكبر مزدوجة) in the Adhan sound picker: Allahu Akbar (double 1), (double 2) and (double 3), localized in English and Arabic.
- Color swatches in the appearance color pickers.

### Changed
- The "قد قامت الصلاة" Iqamah clip is now a clean recording from the Makkah muazzin (both calls, clearly trimmed) — replaces the previous muffled clip.
- The legacy "Adhan Melody 1/2" options are retired from the picker; existing selections now use Sheikh Nasser Al-Qatami's adhan.
- Installs still on the old default now pick up "قد قامت الصلاة" as the Iqamah sound (one-time migration), and sound paths pointing at retired built-in clips are repaired to their section's default automatically.

### Fixed
- The "reset colors" action now restores the correct defaults.

## [0.2.1] - 2026-11-28

### Changed
- Auto-update flow streamlined after the first live update: newer versions now download automatically in the background and the user sees a single notification — click it to install and restart now, or the update simply applies the next time the app exits.

### Added
- Regression tests locking in that installs and updates never erase user settings (Roaming data location, settings roundtrip with custom Iqamah minutes, older-settings merge).

## [0.2.0] - 2026-11-28

### Added
- App version now shown on the General tab of Settings, localized in English and Arabic.
- Clearer prayer-times error messages: the app now distinguishes being offline from the selected service being down, in the UI language, and tells the user to switch providers in Settings when the service is unavailable.

### Changed
- Default Iqamah offsets: Fajr 20 min (was 25), Dhuhr 15 min (was 20); Asr/Maghrib/Isha unchanged. Existing saved settings are not affected.
- The floating mini-pill shows seconds in the countdown by default for new installations.

## [0.1.0] - 2026-11-28

### Added
- First public release: tray badge + floating mini-pill prayer-times view, fully bilingual English/Arabic (RTL).
- Four-stage reminder engine: Pre-Adhan → Adhan → Pre-Iqamah → Iqamah, with a customizable offset for every prayer (0–90 minutes).
- Five prayer-time sources — offline calculation, Al-Adhan, SalahHour, Qatar Calendar House, Waktu Solat — with local caching for offline use.
- One-click location setup: auto-detect or country/city search with coordinates resolved on save.
- Adhan audio with bundled recitations and custom sound files, plus Windows toast notifications.
- Per-user installer (Velopack) with the .NET runtime bundled — installs and updates with no administrator rights.
- In-app auto-updates via GitHub Releases: silent background checks, consent-first download, applied on quit or explicit restart — never forced.
