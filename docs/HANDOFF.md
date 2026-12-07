# Handoff — Monster Rush

Snapshot for the next session. Overwrite, don't append.

## Current state (v1.1.0)
- 3D presentation done (docs/AUTOPILOT_3D.md). 79 EditMode + 27 xUnit tests green. APK: `Builds/MonsterRush.apk` (git-ignored, attached
  to GitHub release v1.1.0).
- Backend: Cloud Code module `MonsterRush` redeployed with hero id (env `production`, Fleet Duel UGS project).
- **Open (owner):** the board `best_runs` does not exist (live SubmitRun returned `LeaderboardUpdated=false`). cloud.unity.com -> project ->
  Products -> Leaderboards -> create `best_runs`, sort Descending, keep best score. No code change or redeploy needed.
- **Open:** never run or profiled on a physical Android device (none attached). Check FPS, safe area, touch and the Low preset there.
- The Editor's test player has scripted test runs (inflated best score) in its server profile; irrelevant until the board exists.

## 3D asset pipeline
Zips in `AssetsSource/` (git-ignored) -> `Tools/MonsterRush/Import Quaternius Assets` -> `Setup 3D Rendering` ->
`Build Visual Library` -> `Rebuild Scenes`. Generated output is committed (`Assets/_Project/Generated`, `Resources/Visuals`).

## Test hooks
`RunController.DebugSpeed / DebugAutoMove / DebugAutoPick / DebugImmortal` (such runs are not sent to the server) and
`Editor/ScreenshotTool.Begin(w,h) -> Save(path) -> End()` for portrait screenshots in play mode via MCP.
MCP `execute_code` compiles C# 6 only.

## Deploy recipe (Cloud Code)
Editor Deployment API through MCP `execute_code`: `EnvironmentsApi.Instance.RefreshAsync()`, then
`Deployments.Instance.DeploymentProviders[..].DeployCommand.ExecuteAsync(items, CancellationToken.None)`. The module needs the dotnet SDK:
set EditorPrefs `DotnetPath` **and** the in-memory `CloudCodePreferences.DotnetPath` (found reflectively by walking the DeployCommand
object graph), or it fails with "Failed to locate dotnet executable".

## How to resume
1. Read `CLAUDE.md`, this file, `docs/ROADMAP.md`, `docs/PROGRESS.md`.
2. Unity MCP: `refresh_unity`, `read_console`, `run_tests`. Only one Unity editor at a time (MCP port 8080).
3. APK: menu `Tools/MonsterRush/Build Android APK` (the MCP call times out, the build finishes in a few minutes).
4. Server tests: `export PATH="$HOME/.dotnet:$PATH"; cd server && dotnet test MonsterRush.Server.sln`.
