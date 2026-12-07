# Handoff — Monster Rush

Snapshot for the next session. Overwrite, don't append.

## Current state (v1.0.0)
- All milestones M1-M6 done; 67 EditMode + 24 xUnit tests green. APK: `Builds/MonsterRush.apk` (git-ignored).
- Backend: Cloud Code module `MonsterRush` is deployed to the Fleet Duel UGS project (env `production`). Verified live: sign-in, GetProfile,
  SubmitRun (accepted, idempotent resend), BuyUpgrade, nickname pushed to UGS.
- **Open:** the Leaderboards service has no `best_runs` board yet, so `SubmitRun` returns `LeaderboardUpdated=false` and the leaderboard
  screen shows "No runs yet". Owner must create it (cloud.unity.com -> project -> Products -> Leaderboards -> create `best_runs`,
  sort Descending, keep best score). No code change or redeploy needed afterwards; a resend of a run puts its score on the board.
- Art is generated pixel art and sound is synthesised (the Kenney download was refused); README says so.
- Boss 2 spawns at 9:00 (BossTimes {300, 540}); victory = kill it or survive to 10:00.
- Test hooks `RunController.DebugSpeed` / `DebugAutoMove` and `Editor/ScreenshotTool` (portrait screenshots via MCP) are kept on purpose.

## Deploy recipe (Cloud Code)
Editor Deployment API through MCP `execute_code`: `EnvironmentsApi.Instance.RefreshAsync()`, then
`DeploymentProviders[..].DeployCommand.ExecuteAsync(items)`. The module needs the dotnet SDK: set EditorPrefs `DotnetPath` **and** the
in-memory `CloudCodePreferences.DotnetPath` (found reflectively by walking the DeployCommand object graph), or it fails with
"Failed to locate dotnet executable".

## How to resume
1. Read `CLAUDE.md`, `docs/AUTOPILOT.md`, this file, `docs/ROADMAP.md`, `docs/PROGRESS.md`.
2. Unity MCP: `refresh_unity`, `read_console`, `run_tests`. Only one Unity editor at a time (MCP port 8080).
3. APK: menu `Tools/MonsterRush/Build Android APK` (the MCP call times out, the build finishes in ~4 min; look for `Builds/MonsterRush.apk`).
4. Server tests: `export PATH="$HOME/.dotnet:$PATH"; cd server && dotnet test MonsterRush.Server.sln`.
