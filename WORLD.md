# WORLD.md — Product Intent Guardrail

**Purpose:** Define what this project exists to do — and what it must NOT become. This file prevents AI (and humans) from adding features that violate the product vision.

---

## Speed Mode

- **mode:** `vibe` — `vibe | standard | guarded` per `_guidelines/01-workflow-methodology/speed-tiered-workflow.md`
- **Set:** 2026-11-28 — lightweight single-user Windows desktop utility with fast iteration; release milestones run full `dotnet test --configuration Release` + manual smoke check.

---

## Capabilities

- **capabilities:** `bilingual` — Arabic (RTL) and English (LTR) Windows desktop UI.

---

## What This Project Is

**Simple Salat Reminder** is a lightweight, reliable Windows 10/11 desktop prayer time & Iqamah reminder app built on `AwqatSalaat.Common`'s proven prayer calculation and API engine, paired with a clean `.NET 10` WPF System Tray + customizable Floating Mini-Pill interface.

It solves two specific gaps: providing **customizable per-prayer Iqamah (الإقامة) countdowns and alerts** (Pre-Adhan → Adhan → Pre-Iqamah → Iqamah), and giving users a **distraction-free, customizable fixed view** (Tray badge + optional floating mini-pill) without fragile Windows 11 taskbar injection hacks.

---

## Core Domains (What We Build)

- **Prayer Schedule & Caching:** Offline calculation (`Adhan-csharp`) and online APIs (`Al-Adhan`, `SalahHour`, `QCH`, `WaktuSolat`) with local JSON caching.
- **4-Stage Reminder & Iqamah Engine:** Configurable global + per-prayer Pre-Adhan alerts, Adhan audio/toast, and per-prayer Iqamah countdowns + alerts.
- **Customizable Fixed View:** System Tray live countdown badge + optional floating always-on-top Mini-Pill (layout, visible fields, font size, opacity, theme, alert colors, corner anchor/drag, fullscreen auto-hide).
- **Zero-Friction Location Setup:** 1-click Auto-Detect (`Geolocator` + IP fallback) and Country/City search with automatic method suggestion.
- **Distribution & Auto-Update (Shipped 2026-11-28):** GitHub Releases installer (Velopack, per-user, no admin rights), in-app consent-first auto-update from the GitHub Releases feed, and the bilingual web landing page on Netlify (landing only — never the update feed). See [ADR 002](docs/adr/002-auto-update-and-distribution.md).

---

## What This Project Is NOT (Guardrails)

### NOT: A Windows Taskbar-Injected Widget
- No `Shell_TrayWnd` `SetParent` window injection, no `UIAutomationClient` taskbar polling, and no legacy Windows 7–10 `CSDeskBand`.

### NOT: A Cloud / Account-Based Platform
- No user accounts, no login, no backend database, no telemetry or tracking. All settings and caches stay local in `%AppData%\SimpleSalatReminder\` (Roaming — per-user; never inside the Velopack-managed install root in LocalAppData).

### NOT: A Bloated Islamic Super-App
- No Quran reader, social feed, tasbih counter, or unrelated widgets. Stay laser-focused on prayer times, Adhan, and Iqamah reminders.

---

## Explicitly Out-of-Scope Features

| Feature | Reason for Rejection | Date Decided |
|---|---|---|
| Windows 11 Taskbar `SetParent` Injection | Fragile across Windows updates, overlaps taskbar icons, requires COM/UIA workarounds | 2026-11-28 |
| Legacy WPF DeskBand (Win 7/8/10) | Deprecated & removed by Microsoft in Windows 11 | 2026-11-28 |
| User Accounts / Cloud Sync | Unnecessary complexity for a local desktop utility | 2026-11-28 |

---

## Target Users

| Role | Description | Primary Needs |
|---|---|---|
| Windows Desktop User | Muslim working/studying on Windows 10/11 | Always-visible next prayer & Iqamah countdown, reliable audio/toast alerts, simple city setup, Arabic & English UI |

---

## Non-Functional Priorities (Ranked)

1. **Reliability** — accurate prayer/Iqamah transitions, offline fallback, clean sleep/wake recovery.
2. **Simplicity** — 1-click location detection, clean UI without technical jargon.
3. **Low Footprint** — fast startup, minimal RAM/CPU, zero Explorer interference.
4. **Bilingual Polish** — full Arabic (RTL) and English (LTR) parity.

---

## Technology Constraints (Non-Negotiable)

- `.NET 10` (`net10.0-windows10.0.19041.0`) WPF + `AwqatSalaat.Common` (`netstandard2.0`).
- Must build cleanly via `dotnet build` / `dotnet test` CLI without requiring Visual Studio or `<COMReference>`.
- Must support both RTL (Arabic) and LTR (English).
