# AI_ARCHITECTURE.md — Detailed Technical Reference (On Demand)

**Purpose:** Deep reference for all subsystems in `SimpleSalatReminder`. Always-read files are `AGENTS.md` and `WORLD.md`.

---

## Subsystems

| Subsystem | Location | Responsibility | MUST NOT |
|---|---|---|---|
| Prayer Core | `src/AwqatSalaat.Common/` | Prayer APIs (`AlAdhan`, `SalahHour`, `QCH`, `WaktuSolat`, offline `LocalClient`), calculation methods, Hijri helpers, localization | Put WPF UI or app-specific Iqamah state here |
| Settings & Cache | `src/SimpleSalatReminder/Models/AppSettings.cs`, `Services/SettingsStore.cs` | Persist `settings.json` & `prayer-cache.json` in `%LocalAppData%\SimpleSalatReminder\`; sync to `AwqatSalaat.Properties.Settings` | Use legacy XML `Settings.settings` for new app features |
| Reminder & Iqamah Engine | `src/SimpleSalatReminder/Services/PrayerReminderEngine.cs` | Pure time-driven 4-stage state machine (`Upcoming`, `PreAdhan`, `WaitingForIqamah`, `PreIqamah`, `AtIqamah`) | Depend on `Dispatcher` or UI controls |
| App Orchestrator | `src/SimpleSalatReminder/Services/AppController.cs` | 1s `DispatcherTimer`, fetches schedules, wires Engine events to `AudioService` & `ToastService` | Block UI thread on network calls |
| Location Lookup | `src/SimpleSalatReminder/Services/LocationLookupService.cs` | 1-click Auto-Detect (`Geolocator` + `ip-api.com` fallback), Nominatim city search, country → method suggestion | Require user to pick raw `LocationDetectionMode` |
| Localization | `src/SimpleSalatReminder/Services/LocalizationService.cs` | EN/AR UI strings, enum labels, RTL detection; works alongside `AwqatSalaat.Helpers.LocaleManager` | Hardcode English strings in XAML/C# |
| Tray & Floating Views | `Services/TrayService.cs`, `Views/MiniPillWindow.xaml`, `Views/PrayersFlyoutWindow.xaml`, `Views/SettingsWindow.xaml` | Dynamic tray badge, customizable floating mini-pill, prayer flyout, 3-tab settings UI | Inject into `Shell_TrayWnd` (`SetParent`) |

---

## Data Flow

- `AppController.StartAsync()` loads `prayer-cache.json`, starts 1s `DispatcherTimer`, and refreshes the month via `PrayerDataService`.
- Every second, `PrayerReminderEngine.Evaluate(DateTime.Now)` computes `ReminderSnapshot` + `DayItems` and emits phase transition events (`PreAdhanStarted`, `AdhanReached`, `PreIqamahStarted`, `IqamahReached`).
- `App.xaml.cs` listens to `AppController.StateUpdated` and updates `TrayService`, `MiniPillWindow`, and `PrayersFlyoutWindow`.
- Saving in `SettingsWindow` auto-geocodes any newly typed city, saves `settings.json`, syncs `AwqatSalaat.Common`, updates startup registry, and refreshes schedules if location/service changed.

---

## Cross-Cutting Rules

- **i18n/RTL:** All UI strings go through `LocalizationService.Get(key, lang)` (and `LocaleManager.Default` for prayer names). Windows apply `FlowDirection` dynamically; hex color inputs keep `FlowDirection="LeftToRight"`.
- **Sleep/Wake Safety:** `AdhanReached` and `IqamahReached` only fire within 60 seconds of the target time so waking a sleeping PC never plays stale audio.
- **Distribution Readiness (Next Milestone):** Keep `SimpleSalatReminder` self-contained/publishable as a single-file or Inno Setup / Velopack package for GitHub Releases + landing page.

---

## How to Change Safely

| Domain | Read first | Then |
|---|---|---|
| Iqamah / Reminder logic | `Services/PrayerReminderEngine.cs` & `Models/AppSettings.cs` | Add unit test in `tests/SimpleSalatReminder.Tests/PrayerReminderEngineTests.cs` |
| UI Strings / Languages | `Services/LocalizationService.cs` | Add both `En` and `Ar` keys + update XAML/code-behind |
| Mini-Pill Appearance | `Models/AppSettings.cs` (`AppearanceSettings`) & `Views/MiniPillWindow.xaml.cs` | Expose control in `SettingsWindow.xaml` Tab 3 |

---

## Decisions (ADRs)

| ADR | Decision | Consequence for Agents |
|---|---|---|
| [docs/adr/001-wpf-tray-and-floating-pill.md](adr/001-wpf-tray-and-floating-pill.md) | Reuse `AwqatSalaat.Common` + build `.NET 10` WPF Tray & Floating Mini-Pill instead of WinUI taskbar injection | Never add `Shell_TrayWnd` `SetParent`, `UIAutomationClient`, or `<COMReference>` |
