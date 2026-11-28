# ADR 001: .NET 10 WPF Tray & Floating Mini-Pill Architecture (Option C)

**Date:** 2026-11-28
**Status:** Accepted

## Context
The upstream `Khiro95/Awqat-Salaat` repository splits into a legacy `.NET 4.7.2` WPF DeskBand (broken on Windows 11) and `AwqatSalaat.WinUI`, which uses `User32.SetParent` onto `Shell_TrayWnd`, `UIAutomationClient` COM references, and fixed pixel widths (`126`/`70`) to inject into the Windows 11 taskbar. In addition, `<COMReference>` fails under `dotnet build` CLI (`MSB4803`) without Visual Studio, and the original `PrayerTimeViewModel` lacks per-prayer Iqamah countdowns and alerts.

## Decision
Reuse `AwqatSalaat.Common` (`netstandard2.0`, from upstream `dev` branch) as the prayer calculation/API engine, and build a focused `.NET 10` WPF application (`SimpleSalatReminder`) featuring:
1. A native System Tray live countdown badge + click flyout.
2. An optional, fully customizable always-on-top Floating Mini-Pill (`WS_EX_TOOLWINDOW`, fullscreen auto-hide).
3. A dedicated 4-stage `PrayerReminderEngine` (`PreAdhan → Adhan → WaitingForIqamah → PreIqamah → AtIqamah`) with per-prayer Iqamah offsets and JSON settings.

## Consequences
- Builds cleanly with `dotnet build` / `dotnet test` CLI (no Visual Studio or COM references required).
- Eliminates ~1,530+ lines of fragile taskbar-injection code and taskbar icon overlap issues.
- Keeps full freedom to customize Mini-Pill layout, sizing, colors, and future auto-update / installer packaging.
