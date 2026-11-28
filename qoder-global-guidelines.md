---
description: Global development guidelines reference for all tasks
---

<!-- BEGIN generated:project-entrypoint — written by sync-guidelines.ps1, do not edit inside -->
**Read `AGENTS.md` first.** It is this project's constitution: its rules, and the `## Skills`
inventory that says when to open each skill. Load the shared guidelines from `_guidelines/` only
when `AGENTS.md` points you at a specific file.
<!-- END generated:project-entrypoint -->

This project references shared guidelines.

Start from the project's own steering files: `AGENTS.md` (binding rules) and `WORLD.md` (product
intent and the declared `mode`). Read `README.md` for orientation when the project is new to you.

If a `_guidelines/` folder exists in the project root (created by `sync-guidelines.ps1`):
  - Open a guideline there directly when you can name the file the task needs
  - Prefix all file loads with `_guidelines/`
  - Use `_guidelines/_index/MASTER_INDEX.md` only as a lookup when you cannot name the file
  - These paths are inside the project and always readable

Otherwise, use the canonical source:
  - Base path: `D:\WebApps\global-guidelines-for-a-vibe-coder\guidelines`
  - Open a guideline by name; use `_index/MASTER_INDEX.md` only as a lookup
