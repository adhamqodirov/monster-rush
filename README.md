# Monster Rush

A top-down **survivor-like for Android** (Unity 6.3, URP 2D). One thumb moves the hero, the weapons fire on their own, and you survive
10 minutes of growing monster hordes and two bosses. Offline-first, with a server-authoritative Cloud Code backend for upgrades and
the leaderboard. RU / EN.

<p align="center">
  <img src="docs/screenshots/01-menu-ru.png" width="19%"> <img src="docs/screenshots/03-run-ru.png" width="19%">
  <img src="docs/screenshots/04-levelup-ru.png" width="19%"> <img src="docs/screenshots/02-upgrades-ru.png" width="19%">
  <img src="docs/screenshots/05-result-ru.png" width="19%">
</p>

## Features
- **Floating virtual joystick** (appears under the thumb), portrait, one-hand play. WASD in the Editor.
- **4 weapons x 5 levels** (Magic Bolt, Orbiting Axes, Chain Lightning, Holy Aura) and **5 passives** (Max HP, Move Speed, Magnet, Might, Haste).
  Level-up offers 1 of 3 cards; maxed items drop out; heal / gold fallbacks.
- **5 enemy types** (Slime, Bat, Golem, Skeleton Archer, Charger) and **2 bosses** (giant slime at 5:00, necromancer at 9:00),
  driven by a data-driven Wave Director (spawn rate, composition and HP multiplier over time, a swarm about every 90 s).
- **Pickups:** XP gems, health potion, magnet, gold. **Meta shop:** 5 permanent stats x 5 levels, bought with run gold.
- **Juice:** hit flash and knockback, floating damage numbers (crits bigger and yellow), death puffs, screen shake, boss hit-stop,
  low-HP vignette, level-up burst and slow motion, synthesised sound for every action, haptics.
- **Backend (Unity Cloud Code):** `SubmitRun` (validated with the same Core rules as the client), `GetProfile`, `BuyUpgrade`, `GetLeaderboard`.
  Local-only mode is fully playable; runs and purchases queue offline and sync later without double payment.
- **Settings:** player name (generated "Hunter 4821" / "Охотник 4821", editable), sound, vibration, performance overlay, language.

## Architecture
```mermaid
flowchart LR
  subgraph Client[Unity client]
    P[Presentation<br/>MonoBehaviours, screens, game systems] --> I[Infrastructure<br/>save, audio, haptics, UGS client]
    P --> A[Application<br/>RunSession, ProgressSync, localization]
    I --> A
    A --> C[Core<br/>pure C#: stats, damage, XP, waves, run validation]
  end
  subgraph Server[Cloud Code module MonsterRush]
    S[RunService<br/>SubmitRun / GetProfile / BuyUpgrade / GetLeaderboard] --> C2[Core<br/>same source files]
    S --> CS[(Cloud Save<br/>profile)]
    S --> LB[(Leaderboards<br/>best_runs)]
  end
  I -- HTTPS --> S
```
`Core` has no `UnityEngine` (asmdef `noEngineReferences`, C# 9 / netstandard2.1). The server csproj compiles the **same files**, so
the client and the referee apply identical rules. Details: [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md), design: [docs/GAME_DESIGN.md](docs/GAME_DESIGN.md).

## Performance
The goal was 300+ enemies. Enemies are plain structs in one array (no Rigidbody, no per-enemy MonoBehaviour), moved in one loop, with a
spatial hash for separation, hits and magnet queries; sprites, projectiles, pickups and damage numbers are pooled; all sprites live in
one generated atlas and share one unlit material.

Measured in the Unity Editor (Play Mode, 1080x2400 Game view, debug overlay on) with ~300-330 enemies alive, three weapons at level 3 firing:

| Metric | Value |
|---|---|
| Gameplay simulation CPU per frame | 0.9 - 1.5 ms (smoothed, includes `RunSession.Tick`) |
| Gen-0 GC collections during the run | **0** |
| Draw calls / SetPass calls | 361 / 10 |
| Triangles | ~4.5k |

These are Editor numbers on a Mac with the Editor in the background (its frame rate then is not meaningful), **not** device
measurements: I could not profile on a physical phone. The simulation cost is the part that scales with enemy count.
Turn on *Settings -> Performance overlay* to see FPS, sim ms, GC0 and counts live.

## Tests
- Unity EditMode: **67** (Core rules, wave director, run validation, upgrade rolls, localization, offline sync queue).
- Server xUnit: **24** (run validation, idempotency, anti-cheat, Cloud Save conflicts, leaderboard outage).
```
# Unity: Window > General > Test Runner > EditMode        or via MCP run_tests
export PATH="$HOME/.dotnet:$PATH"; cd server && dotnet test MonsterRush.Server.sln
```

## Build and deploy
- Android APK: menu **Tools > MonsterRush > Build Android APK** -> `Builds/MonsterRush.apk` (IL2CPP, ARM64, portrait). Version in `Assets/_Project/Editor/ProjectConfigurator.cs`.
- Cloud Code module: `server/MonsterRush.CloudCode`, deployed from the Editor Deployment window (file `Assets/_Project/Server/MonsterRush.ccmr`).
  UGS project: the one linked in Project Settings (environment `production`).
- **One manual step:** the leaderboard `best_runs` must exist in the Unity dashboard (Products -> Leaderboards, sort *Descending*, keep best score).
  Until then the game works, but scores do not reach the board.

## Art and audio credits
The planned CC0 Kenney packs could not be downloaded from the build environment (request refused), so, as the brief allowed, **all art
is generated in code**: pixel sprites are drawn from ASCII rows into one atlas at start-up, UI shapes are rasterised in code, and all
sounds are synthesised at runtime. No third-party art or audio is shipped. Swapping in Kenney sprites only means replacing the atlas build.

## How it was made
Built in pairs with an AI assistant (Claude); every step is logged in [docs/PROGRESS.md](docs/PROGRESS.md) and the brief is in
[docs/AUTOPILOT.md](docs/AUTOPILOT.md). Interview notes (Russian): [docs/INTERVIEW_NOTES.md](docs/INTERVIEW_NOTES.md).
