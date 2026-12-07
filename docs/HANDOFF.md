# Handoff — Monster Rush

Snapshot for the next session. Overwrite, don't append.

## Current state
M0 done: the project is a clean shell (menu + settings, localization, audio, UI toolkit). Gameplay is not started.

## Next step
M1: Core (stats, damage, XP, upgrades, waves, run validation) + EditMode tests. Then M2 (playable vertical slice).

## How to resume
1. Read `CLAUDE.md`, `docs/AUTOPILOT.md` (the task brief), then this file, `docs/ROADMAP.md`, `docs/PROGRESS.md`.
2. Unity MCP: `refresh_unity`, `read_console`, `run_tests`. Fleet Duel's editor must be closed (one editor per MCP port 8080).
3. Build the APK with the menu `Tools/MonsterRush/Build Android APK` (the call times out over MCP but the build finishes, ~4 min;
   look for the "APK built" line in `~/Library/Logs/Unity/Editor.log`).
