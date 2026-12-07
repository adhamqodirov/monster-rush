# Monster Rush

A **3D top-down survivor-like for Android** (Unity 6.3, URP). Pick a hero, move with one thumb while the weapons fire on their own,
and survive 10 minutes of growing monster hordes and two bosses. Offline-first, with a server-authoritative Cloud Code backend for
upgrades and the leaderboard. RU / EN. **[Download the APK](https://github.com/adhamqodirov/monster-rush/releases/latest)**

<p align="center">
  <img src="docs/screenshots/gameplay.gif" width="32%">
  <img src="docs/screenshots/run.png" width="32%">
  <img src="docs/screenshots/boss.png" width="32%">
</p>
<p align="center">
  <img src="docs/screenshots/menu.png" width="24%"> <img src="docs/screenshots/heroes.png" width="24%">
  <img src="docs/screenshots/levelup.png" width="24%"> <img src="docs/screenshots/result.png" width="24%">
</p>

*Screenshots are captured from the Editor at 1080x2400; some use the test hooks (fast-forward, unkillable hero) to reach late-game moments.*

## Features
- **3D stylized world:** angled follow camera with look-ahead and shake, warm sun with soft shadows, fog, bloom and colour grading,
  an endless meadow with procedurally placed trees, rocks and flowers, fireflies.
- **3 heroes** with animated previews: **Wizard** (Magic Bolt, balanced), **Knight** (Orbiting Axes, tough and slow),
  **Ranger** (Piercing Arrow, fast and fragile). The choice is remembered.
- **Floating virtual joystick** (appears under the thumb), portrait, one-hand play. WASD in the Editor.
- **5 weapons x 5 levels** and **5 passives**. Level-up offers 1 of 3 cards; maxed items drop out; heal / gold fallbacks.
- **5 enemy types and 2 bosses** (giant slime at 5:00, necromancer at 9:00) driven by a data-driven Wave Director.
  Bosses get an intro (camera glance, name banner), an HP bar and an arrow when off screen.
- **HUD:** run timeline with boss markers, minimap, hero portrait, HP and XP bars, weapon and passive slots with level pips.
- **Juice:** hit flash and knockback, death animation with dissolve, floating damage numbers, glowing projectiles with trails,
  lightning arcs, screen shake, boss hit-stop, low-HP vignette, synthesised sound, haptics.
- **Meta shop** (5 permanent stats x 5 levels) and a **backend** (Unity Cloud Code): `SubmitRun` (validated with the same Core rules
  as the client, hero id included), `GetProfile`, `BuyUpgrade`, `GetLeaderboard`. Fully playable offline; runs and purchases queue and sync later.
- **Settings:** player name, sound, vibration, high/low graphics (switches to low by itself if FPS stays under 45), FPS overlay, language.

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
Target: 60 FPS on a mid-range Android phone with up to **150 enemies alive** (the Wave Director makes late enemies tougher, not more numerous).

- Enemies are plain structs in one array with a spatial hash: no Rigidbody, no per-enemy MonoBehaviour.
- Monster animations are **baked into mesh frames** at edit time and drawn with `Graphics.RenderMeshInstanced`: no skinned meshes
  and no Animators for the crowd. Only the hero uses an Animator (2 bones per vertex).
- Per-instance tint, hit flash and dissolve instead of material copies; props, pickups, projectiles and effects are instanced too.
- Crowd has blob shadows; real-time shadows only for the hero, bosses and props. The Low preset drops real-time shadows and most post-processing.
- Pools everywhere; no per-frame allocations in the hot paths.

Measured in the **Unity Editor** (Play Mode, Apple M2, scene rendered at 1080x2400, frame cap off, 15 s samples, stationary hero, late-game waves):

| Preset | Average FPS | Enemies alive / on screen | Simulation CPU | Gen-0 GC in 15 s | Batches / SetPass | Triangles |
|---|---|---|---|---|---|---|
| High | ~340 | 136 / 114 | ~0.06 ms | 0 | 215 / 167 | ~739k |
| Low | ~350 | 106 / 92 | ~0.04 ms | 1 | 170 / 129 | ~490k |

**These are not phone numbers.** No Android device was available, so frame rate on real hardware is unverified. The two rows had
different enemy counts, so they are not a like-for-like comparison. Turn on *Settings -> FPS counter* to check on a device.

## Tests
- Unity EditMode: **79** (Core rules, heroes, wave director, run validation, upgrade rolls, localization, offline sync queue).
- Server xUnit: **27** (run validation incl. hero id, idempotency, anti-cheat, Cloud Save conflicts, leaderboard outage).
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
3D models and textures by **[Quaternius](https://quaternius.com)**, all **CC0**: RPG Characters (heroes), Ultimate Monsters,
Stylized Nature MegaKit and Fantasy Props MegaKit (free editions). Only the files in use are in
`Assets/_Project/ThirdParty/Quaternius/` (each folder keeps its licence file).

Everything else is made in code: shaders, effect textures, the ground, UI frames and icons, and all sounds (synthesised at runtime).
To rebuild the generated 3D assets: **Tools > MonsterRush > Import Quaternius Assets** (needs the pack zips in `AssetsSource/`),
then **Build Visual Library**.

## How it was made
Built in pairs with an AI assistant (Claude); every step is logged in [docs/PROGRESS.md](docs/PROGRESS.md) and the brief is in
[docs/AUTOPILOT.md](docs/AUTOPILOT.md) and
[docs/AUTOPILOT_3D.md](docs/AUTOPILOT_3D.md). Interview notes (Russian): [docs/INTERVIEW_NOTES.md](docs/INTERVIEW_NOTES.md).
