# Simple Salat Reminder

A lightweight Windows 10/11 desktop prayer times, Adhan, and **Iqamah (الإقامة)** reminder app built on `.NET 10` WPF and `AwqatSalaat.Common` (derived from [Khiro95/Awqat-Salaat](https://github.com/Khiro95/Awqat-Salaat), MIT License).

- **Product intent & guardrails:** [WORLD.md](WORLD.md)
- **Binding rules & build commands:** [AGENTS.md](AGENTS.md)
- **Subsystem & architecture reference:** [docs/AI_ARCHITECTURE.md](docs/AI_ARCHITECTURE.md)
- **Architecture decisions:** [docs/adr/001-wpf-tray-and-floating-pill.md](docs/adr/001-wpf-tray-and-floating-pill.md)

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
                              LocalizationService, TrayService, AudioService, ToastService, SettingsStore
    Views/                    MiniPillWindow, PrayersFlyoutWindow, SettingsWindow
    Helpers/                  Theme, time formatting, fullscreen & Alt+Tab Win32 helpers
tests/
  SimpleSalatReminder.Tests/  xUnit behavioral tests for the 4-stage reminder & Iqamah engine
docs/
  AI_ARCHITECTURE.md          Subsystem & data-flow reference
  adr/                        Architecture decision records
```

## Documentation Map

| Document | Answers | Read |
|---|---|---|
| [AGENTS.md](AGENTS.md) | Binding rules, stack versions, build commands | every session |
| [WORLD.md](WORLD.md) | Product scope, guardrails, out-of-scope rules | every session |
| [docs/AI_ARCHITECTURE.md](docs/AI_ARCHITECTURE.md) | Subsystems, data flow, safe-change patterns | on demand |
| [docs/adr/](docs/adr/001-wpf-tray-and-floating-pill.md) | Why key architectural choices were made | on demand |
