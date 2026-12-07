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
