# Simple Salat Reminder

A lightweight Windows 10/11 desktop prayer times, Adhan, and **Iqamah (الإقامة)** reminder app built on `.NET 10` WPF and `AwqatSalaat.Common` (derived from [Khiro95/Awqat-Salaat](https://github.com/Khiro95/Awqat-Salaat), MIT License).

- **Product intent & guardrails:** [WORLD.md](WORLD.md)
- **Binding rules & build commands:** [AGENTS.md](AGENTS.md)
- **Subsystem & architecture reference:** [docs/AI_ARCHITECTURE.md](docs/AI_ARCHITECTURE.md)
- **Architecture decisions:** [docs/adr/](docs/adr/) — tray/pill design, auto-update & distribution

## Download & Install

- **Website:** https://simple-salat-reminder.netlify.app (bilingual EN/AR landing page showing the latest version, with a direct download button)
- **Installer:** the website's Download button serves the newest installer directly (it redirects to the current GitHub release asset — no GitHub page visit needed), or [GitHub Releases](https://github.com/gotoayman4/simple-salat-reminder/releases/latest). Per-user install for Windows 10/11 (64-bit), .NET runtime bundled, **no administrator rights needed**.
- **Auto-update:** the app silently checks GitHub Releases after launch and every few hours; downloads and installs happen only with your consent — applied when you quit or explicitly restart, never forced.
- **Releases are cut by CI:** pushing a tag `v*.*.*` matching the csproj `<Version>` builds the installer, publishes the release (which is also the update feed), and deletes every older release — only the newest release is kept. Pushes to `main` produce installer artifacts on the workflow run.

## Quick Start

```powershell
dotnet build SimpleSalatReminder.slnx --configuration Release
dotnet test --configuration Release
dotnet run --project src/SimpleSalatReminder/SimpleSalatReminder.csproj
```

Full build and validation rules live in [AGENTS.md](AGENTS.md#build--validation-commands).

## Structure

```text
src/
  app.ico                     Multi-resolution application icon
  AwqatSalaat.Common/         Shared prayer APIs, offline Adhan math, Hijri/localization (netstandard2.0)
  SimpleSalatReminder/
    Models/                   AppSettings, PrayerReminderConfig, AppearanceSettings, ReminderSnapshot
    Services/                 AppController, PrayerReminderEngine, LocationLookupService,
                              LocalizationService, TrayService, AudioService, ToastService, SettingsStore, UpdateService
    Views/                    MiniPillWindow, PrayersFlyoutWindow, SettingsWindow
    Helpers/                  Theme, time formatting, fullscreen & Alt+Tab Win32 helpers
tests/
  SimpleSalatReminder.Tests/  xUnit behavioral tests for the 4-stage reminder & Iqamah engine
website/                      Static bilingual (EN/AR) landing page deployed to Netlify
.github/workflows/release.yml Build/test/installer pipeline + GitHub Release publishing (update feed)
docs/
  AI_ARCHITECTURE.md          Subsystem & data-flow reference
  adr/                        Architecture decision records
CHANGELOG.md                  User-facing release notes; CI requires an entry per released version
```

## Documentation Map

| Document | Answers | Read |
|---|---|---|
| [AGENTS.md](AGENTS.md) | Binding rules, stack versions, build commands | every session |
| [WORLD.md](WORLD.md) | Product scope, guardrails, out-of-scope rules | every session |
| [docs/AI_ARCHITECTURE.md](docs/AI_ARCHITECTURE.md) | Subsystems, data flow, safe-change patterns | on demand |
| [docs/adr/](docs/adr/001-wpf-tray-and-floating-pill.md) | Why key architectural choices were made | on demand |
