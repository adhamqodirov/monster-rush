# CLAUDE.md — Monster Rush

Mobile top-down survivor-like (Vampire Survivors genre) for Android: one-thumb movement, automatic weapons, 10-minute runs,
bosses at 5:00 and 10:00, meta upgrades, Unity Cloud Code backend (leaderboard, server-authoritative progress).
Design: `docs/GAME_DESIGN.md` · Architecture: `docs/ARCHITECTURE.md` · Task brief: `docs/AUTOPILOT.md`.

## Engine

- Unity **6000.3.30f1** (6.3 LTS), target **Android**, template **Universal 2D (URP)**.
- Do not upgrade the editor or existing packages. Adding a package needs a reason noted in `docs/PROGRESS.md`.

## Repository layout

The Unity project **is** the repo root. `server/` and `docs/` sit next to `Assets/`.

```
/ (repo root = Unity project)
├── Assets/_Project/     all our game content (Scripts/Core, Application, Infrastructure, Presentation, Editor, Tests, Data, Art, …)
├── Packages/  ProjectSettings/
├── server/              Cloud Code C# module + xUnit tests (its .csproj/.sln files ARE committed)
└── docs/                GAME_DESIGN, ARCHITECTURE, ROADMAP, PROGRESS, HANDOFF, INTERVIEW_NOTES
```

Put new game files under `Assets/_Project/`, not loose in `Assets/`.

## Hard rules

1. **Core is pure C#.** `Assets/_Project/Scripts/Core/` must not reference `UnityEngine` (asmdef has `noEngineReferences: true`).
   Keep it C# 9 / .NET Standard 2.1 compatible: the server module compiles the same files.
2. **Never hand-edit `.unity`, `.prefab` or `.asset` YAML.** Make scene/prefab/asset changes via an Editor script or the Editor.
3. **`.meta` files** are committed together with their asset; never delete, rename or regenerate them by hand.
4. **Thin MonoBehaviours**, no DI framework / ECS / event bus, no singleton soup: one composition root (`Bootstrapper`), dependencies passed explicitly.
5. The server is the source of truth for gold, upgrades and leaderboard scores; client-side checks are UX only.
6. Hot paths (enemy update, projectiles, pickups, damage numbers) must not allocate per frame; use pools.

## Language

- Code, comments, commit messages and all docs: **English**. `docs/INTERVIEW_NOTES.md` and the final report: **Russian**.
- When explaining Unity concepts to the user: **Russian**.
- All player-facing text goes through `Loc` (RU/EN); Cyrillic must render.

## Conventions

- Namespaces `MonsterRush.*`; commit format `feat:`, `fix:`, `docs:`, `chore:`, `test:`.
- Binary assets go through Git LFS (see `.gitattributes`).
- Commit and push after each step that leaves the project compiling. Check the console after every change and run the tests.
- Third-party art/audio: CC0 only, credited in the README.

## Workflow

- Check `docs/HANDOFF.md` at the start of a session; update it and `docs/PROGRESS.md` at the end.
- `docs/ROADMAP.md` holds milestones; tick them off there.
- End commit messages with the attribution line given by the session.
