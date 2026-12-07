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
