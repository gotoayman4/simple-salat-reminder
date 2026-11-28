# DEVTOOLS.md — AI Tool Config Directory Reference

**Purpose:** Document non-runtime AI tool and steering directories in this repository.

---

## Directory Inventory

| Directory | Tool / System | Purpose | Commit? | Notes |
|---|---|---|---|---|
| `_guidelines/` | Global Guidelines Sync | Mirrored steering corpus from `D:\WebApps\global-guidelines-for-a-vibe-coder` | ❌ No | Gitignored; refreshed by `sync-guidelines.ps1` |
| `_skills/` | Global Guidelines Sync | Stack-filtered Agent Skills | ❌ No | Gitignored; refreshed by `sync-guidelines.ps1` |
| `.agents/` | Antigravity / Copilot | Project-local agent skills | ❌ No | Gitignored |
| `.github/` | GitHub / Copilot | `copilot-instructions.md` pointer to `AGENTS.md` (and future CI/Release workflows) | ✅ Yes | Core repo infrastructure |
| `docs/` | Steering Docs | `AI_ARCHITECTURE.md`, `adr/` | ✅ Yes | On-demand technical docs |
| `qoder-global-guidelines.md` | Qoder | Project rules pointer | ✅ Yes | Managed by sync |

## Safe Handling Rules

1. Never manually edit files inside `_guidelines/` or `_skills/` — they are overwritten on sync.
2. Keep `AGENTS.md` `<!-- BEGIN generated:* -->` blocks untouched; edit only `## Reference & Project Setup`.
3. Keep `WORLD.md` updated if product scope or `mode` changes.
