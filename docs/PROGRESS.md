# Progress log — Monster Rush

## 2026-12-07 — M0 bootstrap
- Copied the Fleet Duel Unity project (without Library/Temp/Logs/UserSettings/Builds/.git/obj/bin and generated csproj files).
- Removed Battleship content: Core rules and bots, placement/battle/matchmaking/result/statistics screens, online client, Cloud Code module,
  Sea shader/material, icons, Fleet Duel docs and tests.
- Kept and renamed to `MonsterRush.*`: Localization (Loc/Strings/LocalizedText, Cyrillic font generator), AudioService + SoundSynth,
  Settings service, Haptics, the UI toolkit (Ui, Tween*, PopupBase, ScreenBase, Toast, ToggleSwitch, SafeAreaFitter, PressFeedback,
  Palette), Bootstrapper/App pattern, Editor scripts (scene builder, player settings, icon, APK build).
- New: palette (night purple + mint), slime hero art for the icon and menu, new strings and sound ids.
- Removed the Lobby package from the manifest (unused). No packages added.

## 2026-12-07 — M1/M2
- Core (stats, damage/crit, XP curve, upgrade roller, wave director, run validator, meta profile) + 61 EditMode tests.
- Gameplay layer in `Presentation/Game`: struct-array enemies with spatial hash, pooled projectiles/pickups/fx, tiled ground with chunked props, floating joystick.
- Art: generated pixel-art atlas (Kenney download returned "forbidden"; brief allows the fallback).

## 2026-12-07 — M3-M6
- Boss and victory path played through in Play Mode (clock jumped via reflection): boss 1 killed, boss 2 killed -> Victory -> result screen.
  Found and fixed a crash: killing the final boss ended the run (clearing all enemies) before the enemy was released.
- Backend: `RunService` (GetProfile, SubmitRun, BuyUpgrade, GetLeaderboard) with Cloud Save profile (write-lock, retries), RunId idempotency,
  `submitted_too_fast`, leaderboard failures non-fatal. 24 xUnit tests. Deployed through the Editor Deployment API.
- Client: `ProgressSync` (offline queue, optimistic buy, server profile adopted), shop and leaderboard screens, player name pushed to UGS.
- Bugs found by screenshots: shop gold icon blank (atlas built lazily), level-up card title overlapped the NEW badge, settings DONE button overlapped language buttons, missing AudioListener (silent game). All fixed.
- Performance (Editor, ~300-330 enemies): sim 0.9-1.5 ms/frame, 0 GC collections, 361 draw calls / 10 SetPass. Debug overlay shows FPS, sim ms, GC0.
- Docs: README (screenshots, Mermaid), INTERVIEW_NOTES (RU), GAME_DESIGN/ARCHITECTURE updated. Version 1.0.0 (versionCode 2). No packages added.

## 2026-12-07 — v1.1.0: 3D presentation (docs/AUTOPILOT_3D.md)
- Quaternius CC0 subset imported by script (`Import Quaternius Assets`); generated runtime assets by `Build Visual Library`. No packages added.
- Presentation rewritten for 3D: custom toon/ground/fx shaders, instanced `WorldRenderer`, baked monster frames, hero Animator controllers,
  prop field, High/Low URP presets with automatic drop, fantasy HUD, minimap, hero select, 3D menu diorama. Sim and rules unchanged.
- Core/server: 3 heroes, Piercing Arrow, hero id in run summary and validation, 150 enemy cap. 79 EditMode + 27 xUnit tests pass.
- Deviation from the brief: the crowd uses baked mesh animation + instancing instead of Animators with culling.
- Fixed from play-mode screenshots: menu camera passing through trees, screenshot tool dropping the UI, dark language buttons in Settings.
  Runs touched by a test hook are no longer sent to the server (earlier scripted runs today were, from the Editor's test player).
- Cloud Code redeployed. Live test SubmitRun: accepted, hero echoed, `LeaderboardUpdated=false` (board `best_runs` still missing).
- Editor performance (Apple M2, 1080x2400): High ~340 FPS (136 alive / 114 on screen), Low ~350 FPS (106 / 92). No phone measurement.
