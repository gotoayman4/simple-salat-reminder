# Changelog

All notable changes to Simple Salat Reminder are documented here. Format follows
[Keep a Changelog](https://keepachangelog.com); versions follow SemVer. The release
workflow refuses to publish a version that has no entry here, and a version is
never reused once released.

## [0.2.8] - 2026-12-07

### Added
- Settings → General now has a "Check for Updates..." button next to the version number. It runs the same check as the tray menu: a small window reports the result and, when a newer version is waiting, offers to install it and restart.

## [0.2.7] - 2026-12-07

### Fixed
- The refresh and settings icons on the prayer panel are readable again. They were tinted to the panel theme, but the buttons themselves stay light, so on a dark panel the icons turned pale and almost disappeared.
- The refresh icon on the prayer panel no longer looks dead. Refreshing usually returns the same times, so nothing on the panel changed and the button seemed to do nothing; the panel now says it is refreshing and then confirms "Prayer times updated." / "تم تحديث مواقيت الصلاة.".

## [0.2.6] - 2026-12-07

### Fixed
- "Check for Updates..." now answers you inside the app instead of relying on a notification balloon that never appeared. Clicking it opens a small window that confirms the click while the check runs, then tells you the result: "You are running version 0.2.6. No update is available." when there is nothing newer, "Version 0.2.7 is ready to install." with an "Install and restart" button when an update is waiting, or the error text when the check fails.
- An update that arrives from the background check shows that same window, but without pulling focus away from whatever you are doing.
- The refresh and settings icons on the prayer panel are drawn as proper vector shapes now. The emoji characters they used came from a colour font and showed up as blurry, speckled blobs; they also carry readable names for screen readers.

## [0.2.5] - 2026-12-07

### Fixed
- "Check for Updates..." in the tray menu now always answers you. The click is confirmed straight away instead of leaving you in front of a silent app while the check runs, a check that is already running tells you so instead of being ignored, and a build that is not installed explains that updates apply to the installed version.
- The tray update entry now shows where the update stands — "Checking for updates..." while it runs, "Update ready — click to install" once the download is done — and a downloaded update can be installed straight from that menu, so the result no longer disappears when the notification expires.

## [0.2.4] - 2026-12-07

### Fixed
- The "Stop Sound" button on the prayer reminder notification now really stops the adhan or iqamah sound. Windows hands the button click to the app on a background thread, where the audio player refused the command, so the sound kept playing.
- The "Dismiss" button on the reminder notification now dismisses the alert reliably — it was affected by the same problem.

## [0.2.3] - 2026-11-30

### Added
- Location setup now has its own settings tab ("Location & Calculation" / "الموقع والحساب"), separate from the general preferences.
- Fresh installs auto-detect your country and city on first launch (5-second limit), set the matching calculation method, and fall back to the Doha reference when offline or when permission is declined.
- The City field is an editable dropdown with suggested cities per country (Qatar, Saudi Arabia, UAE, Kuwait, Bahrain, Oman, Egypt, Turkey, Maghreb, Malaysia, Indonesia, Pakistan, India, Bangladesh, UK, US, Canada, France, Germany) alongside the existing Search City action.
- A QCH (Qatar Calendar House) city picker that appears only when that provider is selected.
- Every calculation method is shown by its proper name in both languages (for example "Umm Al-Qura University, Makkah" / "جامعة أم القرى، مكة المكرمة") instead of a raw identifier, sorted alphabetically.

### Changed
- New installations default to the Qatar Calendar House provider with Doha; picking a country other than Qatar switches the provider to the offline calculator automatically.
- After Isha the countdown now moves on to tomorrow's Fajr instead of sticking: single-day providers reuse today's timings for tomorrow, and monthly providers pull next month's schedule on the last day of the month.

### Fixed
- The floating mini-pill keeps its always-on-top position: it regains topmost status when Windows or another topmost app strips it, and it un-minimizes itself on the next update.
- The mini-pill re-anchors after any display change (resolution, monitor connected/disconnected, docking) and is pulled back on-screen when it ends up outside every monitor, while a position you chose on a second monitor is preserved.
- Fullscreen auto-hide no longer mistakes a maximized window for fullscreen, and correctly detects true fullscreen games, video presentations and the lock screen.
- An accidental Alt+F4 on the mini-pill no longer destroys the floating view (hide it from the tray menu instead), and exiting the app from the tray now closes the pill for good.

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
