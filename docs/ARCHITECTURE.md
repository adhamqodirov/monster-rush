# Architecture — Monster Rush

## 1. Layers
```
Core            pure C# (noEngineReferences, C# 9 / netstandard2.1). Stats and modifiers, damage formula, XP curve, upgrade roll,
                wave director math, run summary + run validation. Compiled into the client AND the Cloud Code module.
Application     RunSession state machine, meta progression, settings, localization, service interfaces. No UnityEngine types
                except where noted (Application references Core only).
Infrastructure  PlayerPrefs/JSON save, audio (synthesised), haptics, UGS client (Auth, Cloud Code).
Presentation    MonoBehaviours: Bootstrapper (composition root), App (navigation); World/ (3D stage, camera, props, instancing),
                Game/ (hero, enemies, weapons, projectiles, pickups, effects), HUD, minimap, screens, UI toolkit built from code.
```
Dependencies point inward: Presentation → Infrastructure → Application → Core.

## 2. Rules
- One composition root (`Bootstrapper`); services are passed explicitly (`AppServices`). No singletons.
- UI is built from code (no prefabs, no hand-edited YAML); the Boot scene holds a camera, the sun (with fog and ambient settings) and the `Bootstrapper`.
- Events for HUD updates (the run session raises C# events, the HUD subscribes).
- Data-driven content: ScriptableObjects (weapons per level, enemies, bosses, wave timeline, passives, shop upgrades) are created by
  an Editor script. Core consumes plain data (`*Def` structs) so the server can load the same numbers from JSON.

## 3. Rendering (3D) and performance (target: 60 FPS on a mid-range phone, up to 150 enemies alive)
The simulation is still 2D (`Vector2`); the view draws a point `(x, y)` on the ground plane as `(x, 0, y)`. Rules, backend and tests
did not change when the presentation went from sprites to 3D.

- `World/Stage` owns the camera, light-dependent settings, post volume, ground, prop field and quality preset. Gameplay systems
  advance in `Update` and queue draws from `Stage.LateUpdate` through one callback.
- `World/WorldRenderer` batches everything by (mesh, material, shadow flag) and draws with `Graphics.RenderMeshInstanced`;
  per-instance tint, hit flash and dissolve are shader arrays.
- Monsters: `Editor/Visuals/CharacterBuilder` bakes move / attack / death clips into mesh frames (`BakedMonster` assets). No skinning
  at runtime for the crowd. Heroes are prefabs with a generated Animator Controller (idle-run blend, upper-body attack/hit layer, death).
- `Editor/Visuals/VisualBuilder` generates all materials, textures, meshes and prefabs from the CC0 packs into `Generated/` and
  collects them in `Resources/Visuals/VisualLibrary`.
- Two URP pipeline assets and volume profiles (High / Low); `QualityGovernor` drops to Low when FPS stays under 45 for 5 s.
- No Rigidbody per enemy: one struct array, spatial hash for separation, hits and magnet queries. Pools for projectiles, pickups,
  effects, damage numbers and minimap dots. The minimap reads the simulation arrays (no second camera).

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
