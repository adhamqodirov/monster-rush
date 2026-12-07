# Handoff — Monster Rush

Snapshot for the next session. Overwrite, don't append.

## Current state
- M1 done: Core + 61 EditMode tests green.
- M2 done: playable run (hero, floating joystick, chunked ground, 5 enemy types + 2 bosses, 4 weapons, 5 passives, pickups,
  level-up cards, HUD, pause with build list, result screen, juice basics). Verified in Play Mode: spawn, damage numbers, XP, level-up, death -> result.
- M3 mostly in: Wave Director, bosses, swarms and victory are wired but bosses/victory are not yet played through end to end.
- Art is generated pixel art (Kenney downloads were blocked); say so in the README.
- Boss 2 is at 9:00, not 10:00 (so it can be fought); victory = kill it or survive to 10:00. Document in GAME_DESIGN.

## Next step
Checkpoint A APK, then: boss/victory playthrough test (use `RunController.DebugSpeed` / `DebugAutoMove`), M4 (upgrade shop, settings polish, audio check), M5 (Cloud Code), M6 (perf, README, INTERVIEW_NOTES, v1.0.0).

## How to resume
1. Read `CLAUDE.md`, `docs/AUTOPILOT.md` (the task brief), then this file, `docs/ROADMAP.md`, `docs/PROGRESS.md`.
2. Unity MCP: `refresh_unity`, `read_console`, `run_tests`. Fleet Duel's editor must be closed (one editor per MCP port 8080).
3. Build the APK with the menu `Tools/MonsterRush/Build Android APK` (the call times out over MCP but the build finishes, ~4 min;
   look for the "APK built" line in `~/Library/Logs/Unity/Editor.log`).
