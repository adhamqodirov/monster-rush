# NEXT GAME — "Monster Rush" (survivor-like) — bootstrap + full autopilot

Context: the employer reviewed Fleet Duel (Battleship) and asked for an **action game: character movement, attack, damage, death** — a survivor-like (Vampire Survivors genre). A competitor candidate's reference build ("SurvivorProto") already has the genre basics, so ours must be clearly **better in polish, content and engineering**.

Reference build (analysed from its APK — do not copy, beat it): Unity 6.3, 3D URP, single Assembly-CSharp with singleton GameManager; virtual joystick; circular arena; 3 enemy types (basic, fast, tank) with pooling + spatial grid separation and contact damage; XP gems with magnet; level-up panel with 3 random upgrades (~20 lambda upgrades); 2 weapons (magic wand projectiles with count/pierce/spread, orbiting blades); HP bar, XP bar, timer, kills, floating damage numbers, damage flash, camera follow + shake, game-over stats, restart. No boss, no meta progression, no backend, no localization, no settings, no tests, no data-driven config.

---

## PART 0 — Bootstrap the new project (run this part from the Fleet Duel session)

1. Create `~/Projects/MonsterRush` as a new Unity project **by copying the Fleet Duel project** (same Unity 6000.3.30f1, URP 2D, Android settings, MCP for Unity package, build script) — copy everything except `Library/`, `Temp/`, `Logs/`, `UserSettings/`, `Builds/`, `.git/`, `obj/`, `bin/`.
2. In the copy: remove all Battleship-specific code, scenes, server module and docs (Core rules, Board/Placement/Battle screens, Cloud Code module `SeaBattle`, Fleet Duel docs). **Keep and rename namespaces to `MonsterRush.*`**: Localization (Loc/Strings/LocalizedText + Cyrillic font setup), AudioService + SoundSynth, Settings/Statistics services, Haptics, UI toolkit (Ui, Tween*, PopupBase, ScreenBase, Toast, ToggleSwitch, SafeAreaFitter, PressFeedback, Palette), Bootstrapper/App pattern, Editor build script, `.gitignore`, `.gitattributes`, CLAUDE.md (rewrite for the new game, keep the workflow and hard rules).
3. Player Settings: product name `Monster Rush`, package id `com.adhamqodirov.monsterrush`, version 0.1.0, **portrait only** (one-hand mobile play). New placeholder icon.
4. Copy this file into the new project as `docs/AUTOPILOT.md`; write `docs/GAME_DESIGN.md` and `docs/ARCHITECTURE.md` for the new game from PARTS 1–3 below.
5. `git init -b main`, git lfs, first commit, create a **public** GitHub repo `monster-rush` with `gh repo create adhamqodirov/monster-rush --public --source . --push`.
6. Register MCP for the new folder (`claude mcp add` scoped to `~/Projects/MonsterRush`, same as Fleet Duel's UnityMCP config).
7. **Quit the Fleet Duel Unity editor** (both editors would fight over MCP port 8080), then open the new project: `/Applications/Unity/Hub/Editor/6000.3.30f1/Unity.app/Contents/MacOS/Unity -projectPath ~/Projects/MonsterRush &`. Wait until it compiles without errors.
8. **Try to continue in this same session without the owner:** the UnityMCP server is HTTP on localhost:8080, so once the Fleet Duel editor is closed and the Monster Rush editor is running with MCP for Unity started, this session's UnityMCP tools should talk to the new editor (reconnect if needed). Verify it really is the new project (e.g. read project path / list scenes via MCP). If it works, work in `~/Projects/MonsterRush` (absolute paths, `cd` there for shell commands) and **go straight on to PART 1 → PART 4 without stopping.**
   Only if MCP cannot reach the new editor: tell the owner in Russian exactly: «Закрой этот Claude Code (/exit), затем выполни: `cd ~/Projects/MonsterRush && claude --model sonnet`, включи auto mode и напиши: `Execute docs/AUTOPILOT.md from PART 1 to the end.`» and stop.

---

## PART 1 — Game design (spec)

**Pitch:** top-down 2D survivor. A hero alone in a dark forest/graveyard fights growing monster hordes for 10 minutes. Movement is the only input; weapons fire automatically. Bosses at 5:00 and 10:00. Survive 10:00 = victory.

**Controls:** floating virtual joystick (appears where the thumb touches, anywhere on screen), keyboard WASD in Editor. Portrait.

**Hero:** HP, move speed, armor, magnet radius, damage %, cooldown %, regen. Invulnerability frames after a hit (0.5 s) with blink. Death animation → Game Over.

**Weapons (4), each with 5 levels:**
- Magic Bolt — homing projectile at nearest enemy; levels add count/damage/pierce.
- Orbiting Axes — rotating blades around the hero.
- Chain Lightning — strikes a random enemy and chains to neighbours.
- Holy Aura — damage zone around the hero, pulses.
**Passives (5):** Max HP, Move Speed, Magnet, Might (damage), Haste (cooldown). Level-up: choose 1 of 3 cards (weapon/passive/level-up of owned); maxed items excluded; fallback "Heal 30% / +gold".

**Enemies (5) + bosses:**
- Slime (basic walker), Bat (fast, low HP, zig-zag), Golem (tank, slow, knockback-resistant), Skeleton Archer (keeps distance, shoots arrows), Charger (telegraphed dash).
- Boss 1 at 5:00 (giant slime: jump slam + splits), Boss 2 at 10:00 (necromancer: summons + radial projectiles). Boss HP bar on top. Killing the 10:00 boss (or surviving to 10:00) = victory.
- Wave Director: data-driven curve over time (spawn rate, composition, HP multiplier), spawn just outside the camera, cap on alive enemies, special "swarm" events every ~90 s.

**Pickups:** XP gems (3 tiers; merge distant gems when > N to stay performant), health potion (rare), magnet item (pulls all gems), gold coins.

**Meta progression:** gold earned per run → **Upgrade Shop** in main menu (5 permanent stats, 5 levels each, rising cost). Saved locally and in the cloud (Part 3).

**Juice (required):** hit flash + knockback, floating damage numbers (crit in yellow, bigger), death puff particles, gem sparkle, screen shake on big hits, short hit-stop on boss hits, low-HP red vignette + heartbeat, level-up burst + slow-mo during card choice, smooth camera follow, sounds for every action (reuse SoundSynth or Kenney audio), haptics.

**Screens:** Boot → Main Menu (Play, Upgrades, Leaderboard, Settings, RU/EN) → Run (HUD: HP bar, XP bar + level, timer, kills, gold, pause) → Level-Up cards → Pause (current build: weapons/passives with levels, Resume, Quit) → Result (Victory/Death, time, kills, level, gold earned, best, Retry, Menu). All text localized RU/EN (reuse localization; Cyrillic must render).

**Art:** use free **CC0 Kenney** packs (download from kenney.nl with curl; record exact packs and license in README): e.g. *Tiny Dungeon* / *Tiny Town* (hero, monsters, tiles, props), *Particle Pack*, *Interface Sounds* / *Impact Sounds* / *RPG Audio*. Pixel-art: point filtering, consistent pixels-per-unit, pixel-perfect camera or integer scaling. Ground: large tiled ground with scattered props (graves, trees, rocks) generated around the player (chunked, infinite feel). Procedural squash/bob animation for walking if sprite sheets lack frames. If downloads are blocked, fall back to generated art and say so.

## PART 2 — Engineering requirements

- **Architecture (reuse Fleet Duel's proven layering):** `Core` (pure C#, no UnityEngine, asmdef noEngineReferences): stats & modifiers, damage formula (crit), XP curve, upgrade roll rules, wave director math, run summary + **run validation rules** (shared with the Cloud Code module). `Application`: RunSession/state machine (Playing, LevelUp, Paused, BossIntro, Victory, Death), meta progression, services interfaces. `Infrastructure`: save, audio, haptics, UGS. `Presentation`: MonoBehaviours (hero controller, enemy views, weapons, projectiles, pickups, HUD, screens).
- **Data-driven:** ScriptableObjects for weapons (per-level stats), enemies, bosses, waves timeline, passives, shop upgrades. Balancing without code changes.
- **Performance target: 300+ enemies at 60 FPS on a mid-range Android phone.** No Rigidbody per enemy; move enemies in one manager loop (or Burst job if needed), spatial hash grid for separation, hit queries and magnet; object pooling for enemies, projectiles, gems, numbers, particles; zero per-frame GC allocations in hot paths; sprite atlas; SRP batcher. Add a debug overlay (FPS, alive enemies) toggleable in Settings. Measure in the Editor profiler and note numbers in README.
- **Tests:** EditMode tests for Core (XP curve, damage/crit, stat modifiers stacking, upgrade roll excludes maxed, wave director output over time, run validation accept/reject). xUnit tests for the server module.
- No singletons-everywhere: one composition root (Bootstrapper), dependencies passed explicitly; events for HUD updates.

## PART 3 — Backend with Unity Cloud Code (employer cares about it)

- Reuse the same UGS project already linked for Fleet Duel (copy cloudProjectId) or create a new one — prefer reuse. Services: Authentication (anonymous), **Leaderboards**, Cloud Save, Cloud Code. If Leaderboards is not enabled, ask the owner once in Russian with click-by-click steps (cloud.unity.com → Products → Leaderboards → create leaderboard `best_runs`, sort descending, score = survival seconds × 1000 + kills).
- Cloud Code C# module `MonsterRush`:
  - `SubmitRun(summary)` — validates plausibility with the shared Core rules (time ≤ 600 s + tolerance, kills per second cap, level vs XP possible, gold consistent with kills), then writes leaderboard score and adds gold to the server-side wallet. Rejects invalid runs with a reason.
  - `GetProfile()` / `BuyUpgrade(id)` — meta progression is **server-authoritative** in Cloud Save (client cannot grant itself gold or upgrades). Offline: local progress queues runs and syncs when online; local-only mode must still be fully playable.
  - `GetLeaderboard()` — top 20 + player's rank, with player nicknames (auto-generated «Охотник 4821» / "Hunter 4821", editable).
- Leaderboard screen in the main menu. Deploy via the Editor Deployment API (same approach as Fleet Duel's HANDOFF).

## PART 4 — Milestones, checkpoints, release

1. M1 Core + tests. M2 hero movement, camera, ground, 2 enemies, Magic Bolt, damage/death, XP/level-up → **playable APK (Checkpoint A: report to owner, continue)**. M3 all weapons/passives/enemies, Wave Director, bosses, victory. M4 juice, audio, menus, meta shop, RU/EN, settings. M5 Cloud Code backend + leaderboard. M6 performance pass on device-like settings, polish, README (screenshots/GIF, architecture Mermaid diagram, Kenney credits), `docs/INTERVIEW_NOTES.md` in Russian (architecture, performance techniques, Cloud Code anti-cheat, 10 likely interview questions with answers), version 1.0.0, `Builds/MonsterRush.apk`, tag `v1.0.0`, push.
2. Same hard rules as Fleet Duel AUTOPILOT: never hand-edit scene/prefab YAML (build from code/Editor scripts), check console after every step, run tests, real results only, commit+push often, keep HANDOFF/PROGRESS current for resuming after usage limits.
3. Final report in Russian: what's in the game, how it beats a basic survivor prototype (bullet list the owner can send to the employer), APK path, known issues.
