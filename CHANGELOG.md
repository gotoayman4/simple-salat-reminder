# Changelog

All notable changes to Simple Salat Reminder are documented here. Format follows
[Keep a Changelog](https://keepachangelog.com); versions follow SemVer. The release
workflow refuses to publish a version that has no entry here, and a version is
never reused once released.

## [0.1.0] - 2026-11-28

### Added
- First public release: tray badge + floating mini-pill prayer-times view, fully bilingual English/Arabic (RTL).
- Four-stage reminder engine: Pre-Adhan → Adhan → Pre-Iqamah → Iqamah, with a customizable offset for every prayer (0–90 minutes).
- Five prayer-time sources — offline calculation, Al-Adhan, SalahHour, Qatar Calendar House, Waktu Solat — with local caching for offline use.
- One-click location setup: auto-detect or country/city search with coordinates resolved on save.
- Adhan audio with bundled recitations and custom sound files, plus Windows toast notifications.
- Per-user installer (Velopack) with the .NET runtime bundled — installs and updates with no administrator rights.
- In-app auto-updates via GitHub Releases: silent background checks, consent-first download, applied on quit or explicit restart — never forced.
