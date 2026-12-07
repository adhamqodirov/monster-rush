# Game design — Monster Rush

## 1. Pitch
Top-down 2D survivor. A hero alone in a dark graveyard fights growing monster hordes for **10 minutes**. Movement is the only
input; weapons fire automatically. Bosses at **5:00** and **9:00**. Killing the second boss, or surviving to 10:00, is victory.

## 2. Controls
Floating virtual joystick (appears where the thumb touches, anywhere on screen). WASD / arrows in the Editor. Portrait only.

## 3. Hero
Stats: max HP, move speed, armor, magnet radius, damage %, cooldown %, regen. 0.5 s invulnerability after a hit, with blink.
Death plays an animation, then Game Over.

## 4. Weapons (4 × 5 levels)
| Weapon | Behaviour | Levels add |
|---|---|---|
| Magic Bolt | homing projectile at the nearest enemy | count, damage, pierce |
| Orbiting Axes | blades rotating around the hero | count, damage, radius/speed |
| Chain Lightning | strikes a random enemy, chains to neighbours | chain count, damage |
| Holy Aura | pulsing damage zone around the hero | radius, damage, pulse rate |

## 5. Passives (5)
Max HP, Move Speed, Magnet, Might (damage), Haste (cooldown).

**Level-up:** pick 1 of 3 cards (new weapon / new passive / level-up of an owned item). Maxed items are excluded. When nothing is
left the fallback cards are "Heal 30%" and "+gold". The game slows to a near stop while choosing.

## 6. Enemies
| Enemy | Role |
|---|---|
| Slime | basic walker |
| Bat | fast, low HP, zig-zag |
| Golem | tank, slow, knockback-resistant |
| Skeleton Archer | keeps distance, shoots arrows |
| Charger | telegraphed dash |
| **Boss 1** (5:00) | giant slime: jump slam, splits on death |
| **Boss 2** (9:00) | necromancer: summons, radial projectiles. Spawns at 9:00 rather than 10:00 so the player can actually fight it before the run ends |

Boss HP bar on top. **Wave Director:** a data-driven timeline (spawn rate, composition, HP multiplier over time); spawn just outside
the camera; cap on alive enemies; a "swarm" event about every 90 s.

## 7. Pickups
XP gems (3 tiers; distant gems merge when there are too many), health potion (rare), magnet item (pulls every gem), gold coins.

## 8. Meta progression
Gold earned per run is spent in the **Upgrade Shop** (5 permanent stats × 5 levels, rising cost). Stored on the server (Cloud Save)
and mirrored locally; local-only mode stays fully playable.

## 9. Juice (required)
Hit flash + knockback, floating damage numbers (crits yellow and bigger), death puffs, gem sparkle, screen shake on big hits, short
hit-stop on boss hits, low-HP red vignette, level-up burst + slow-mo during card choice, smooth camera follow, a sound and a haptic for
every action.

## 10. Screens
Boot → Main Menu (Play, Upgrades, Leaderboard, Settings, RU/EN) → Run (HUD: HP bar, XP bar + level, timer, kills, gold, pause) →
Level-Up cards → Pause (current build, Resume, Quit) → Result (Victory/Death, time, kills, level, gold earned, best, Retry, Menu).
All text is localized RU/EN.

## 11. Art and audio
The Kenney download was refused from the build environment, so the brief's fallback applies: **all art is generated pixel art**
(`GameSprites` draws every sprite from ASCII rows into one atlas at start-up, 16 px per unit, point filtering; UI art comes from `Raster`).
Infinite-feel ground from a tiled sprite plus chunked props. All sounds are synthesised (`SoundSynth`), no audio files.

## 12. Leaderboard score
`score = survival seconds × 1000 + kills`, sorted descending (leaderboard `best_runs`).
