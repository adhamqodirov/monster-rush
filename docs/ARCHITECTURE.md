# Architecture — Monster Rush

## 1. Layers
```
Core            pure C# (noEngineReferences, C# 9 / netstandard2.1). Stats and modifiers, damage formula, XP curve, upgrade roll,
                wave director math, run summary + run validation. Compiled into the client AND the Cloud Code module.
Application     RunSession state machine, meta progression, settings, localization, service interfaces. No UnityEngine types
                except where noted (Application references Core only).
Infrastructure  PlayerPrefs/JSON save, audio (synthesised), haptics, UGS client (Auth, Cloud Code).
Presentation    MonoBehaviours: Bootstrapper (composition root), App (navigation), hero, enemies, weapons, projectiles, pickups,
                HUD, screens, tweens, UI toolkit built from code.
```
Dependencies point inward: Presentation → Infrastructure → Application → Core.

## 2. Rules
- One composition root (`Bootstrapper`); services are passed explicitly (`AppServices`). No singletons.
- UI is built from code (no prefabs, no hand-edited YAML); the Boot scene holds a camera and the `Bootstrapper`.
- Events for HUD updates (the run session raises C# events, the HUD subscribes).
- Data-driven content: ScriptableObjects (weapons per level, enemies, bosses, wave timeline, passives, shop upgrades) are created by
  an Editor script. Core consumes plain data (`*Def` structs) so the server can load the same numbers from JSON.

## 3. Performance plan (target: 300+ enemies at 60 FPS on a mid-range phone)
- No Rigidbody per enemy: `EnemySystem` keeps enemies in one struct array (capacity 480) advanced in a single loop.
- Spatial hash grid for separation, projectile hits and gem magnet queries.
- `SpritePool` / pooled projectiles, pickups, fx and damage numbers. Zero per-frame GC allocations in hot paths (the debug overlay shows the GC0 counter).
- One generated sprite atlas and one shared unlit sprite material, an alive-enemy cap. The debug overlay (FPS, simulation ms, GC0, alive counts) is toggled in Settings.

## 4. Backend (Unity Cloud Code module `MonsterRush`)
Same UGS project as Fleet Duel (anonymous Authentication, Cloud Save, Cloud Code, Leaderboards).
- `SubmitRun(summary)`: validates plausibility with the shared Core rules (time ≤ 600 s + tolerance, kills-per-second cap,
  level reachable with the XP gained, gold consistent with kills), then writes the leaderboard score and credits the server-side wallet;
  rejects with a reason.
- `GetProfile()` / `BuyUpgrade(id)`: meta progression lives in Cloud Save, server-authoritative.
- `GetLeaderboard()`: top 20 plus the caller's rank, with nicknames.
- Offline: runs queue locally and sync later; local-only mode is fully playable.

## 5. Tests
EditMode (Core: XP curve, damage/crit, modifier stacking, upgrade roll, wave director, run validation) and xUnit for the server module.

## 6. Sync model (offline-first)
`ProgressSync` keeps a local queue of finished runs and purchases (`ProfileService`, PlayerPrefs JSON). When the backend is reachable it
sends them in order and then adopts the server profile as the truth. Each run has a `RunId`; the server remembers the last 30 and
returns `Duplicate` for a resend, so a retry never pays twice. The leaderboard is best-effort: if it is down or not set up, the run
and its gold are still saved and the next resend of the same run puts the score on the board.
