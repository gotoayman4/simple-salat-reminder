# ADR 002: Velopack Auto-Update + GitHub Releases Feed + Per-User Installer

**Date:** 2026-11-28
**Status:** Accepted

## Context
The app needed distribution (AGENTS.md "Distribution (next)" and WORLD.md's "Distribution & Auto-Update" milestone): a website, an installer EXE for v0.1.0 built by CI, and in-app auto-updates. The steering repo's `electron-auto-update` skill is Electron-only (`electron-updater`), so its stack-agnostic architecture was ported instead: GitHub Releases is the only update feed, no token ships in the app, consent-first updates (never a forced restart), SemVer with tag = `v` + `<Version>`, one version per release never reused, keep current + previous stable releases, and never a hand-rolled "download the exe and run it" updater. The user additionally required a **per-user installer with no administrator/UAC elevation** and chose a self-contained bundle (no .NET prerequisite for users).

## Decision
1. **Velopack 1.2.161** (library `Velopack`, CLI tool `vpk`) produces both the installer (`SimpleSalatReminder-win-Setup.exe`) and the update packages from one command. Its default install mode is **per-user**: destination `%LocalAppData%\SimpleSalatReminder`, HKCU-only registry (uninstall key, shortcuts), `asInvoker` manifest — no elevation to install, update, or uninstall.
2. **Update feed = GitHub Releases** of this public repo (`https://github.com/gotoayman4/simple-salat-reminder`), consumed tokenless by `GithubSource` in `UpdateService`. Checks: silent ~30 s after startup then 4-hourly; **download is automatic** once a newer release is found (owner decision 2026-11-28, v0.2.1, after the first live update showed three separate prompts); the user then sees **exactly one notification** — click the tray balloon to install and restart now, or the update applies on next exit (`ApplyUpdatesAndExit`) — never mid-session, never a forced restart. Consent applies to the install only. User-initiated "Check for Updates" surfaces ready / up-to-date / failed as one balloon; silent-cycle errors stay invisible and retry next cycle.
3. **CI (`.github/workflows/release.yml`):** push to `main` → build + test gate → self-contained `win-x64` publish → `vpk pack` → downloadable workflow artifact. Tag `v*.*.*` (must equal `v` + csproj `<Version>`, and `CHANGELOG.md` must have a `## [version]` section) → same pipeline downloads the previous release's own full package (exactly one delta base — a wildcard pattern made every release re-ship all inherited full packages), publishes a GitHub Release marked latest (this release *is* the feed) with every packed asset verified, then **deletes all older releases and their tags** — retention is latest-only per owner decision (2026-11-28, superseding the skill's "keep current + previous" default; the delta base is fetched before deletion so updates stay incremental).
4. **Website:** dependency-free bilingual EN/AR static page in `website/` published to Netlify as the **landing/download page only** — it links to GitHub Releases and never hosts the feed or installers.
5. **User data location:** `%AppData%\SimpleSalatReminder\` (Roaming). Velopack owns and recreates `%LocalAppData%\SimpleSalatReminder\` (the install root) on install/overwrite — storing data there destroyed settings during smoke-testing. `SettingsStore` migrates any legacy LocalAppData files once.

## Consequences
- Users install and update with zero prerequisites (self-contained, ~106 MB setup) and zero admin prompts.
- The first published version arrives by hand (install from the v0.1.0 release); updates flow from v0.1.1 onward.
- Builds are unsigned — SmartScreen may warn on first run; the website discloses this. Revisit signing (Azure Trusted Signing or an OV certificate) if user reports become frequent.
- `VelopackApp.Build().Run()` must remain the first statement in `App.OnStartup` (before the single-instance mutex) so Velopack's install/update hooks process correctly; the mutex gained a short grace period to tolerate update-restart races.
- Every future release requires: bump `<Version>`, add a `CHANGELOG.md` section, tag `v<version>`.
