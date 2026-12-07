# Game design — Monster Rush

## 1. Pitch
Top-down 3D survivor (angled camera). A hero alone in a monster-filled meadow fights growing monster hordes for **10 minutes**. Movement is the only
input; weapons fire automatically. Bosses at **5:00** and **9:00**. Killing the second boss, or surviving to 10:00, is victory.

## 2. Controls
Floating virtual joystick (appears where the thumb touches, anywhere on screen). WASD / arrows in the Editor. Portrait only.

## 3. Heroes
| Hero | Starts with | HP | Speed | Armor | Crit |
|---|---|---|---|---|---|
| Wizard (balanced) | Magic Bolt | 100 | 4.2 | 0 | 5% |
| Knight (tough, slow) | Orbiting Axes | 140 | 3.7 | 2 | 5% |
| Ranger (fast, fragile) | Piercing Arrow | 80 | 4.8 | 0 | 12% |

Chosen on the Hero Select screen after "Play" and remembered. The hero id is part of the run summary and validated by the server.
Piercing Arrow (the fifth weapon) flies straight through enemies.

## 4. Weapons (5 × 5 levels)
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
Boot → Main Menu (3D hero in the forest; Play, Upgrades, Leaderboard, Settings, RU/EN) → Hero Select → Run (HUD: run timeline with
boss markers, timer, score, gold, pause; portrait, HP, XP + level, weapon/passive slots; minimap; boss bar and off-screen arrow) →
Level-Up cards → Pause (current build, Resume, Quit) → Result (Victory/Death, time, kills, level, gold earned, best, Retry, Menu).
All text is localized RU/EN.

## 11. Art and audio
Stylized 3D with Quaternius CC0 models (heroes, monsters, nature, props), custom toon shaders, a warm late-afternoon sun, fog and bloom.
Monsters: Slime = pink blob, Bat = small dragon, Golem = yeti, Skeleton Archer = wizard blob, Charger = demon, bosses = giant spiky
blob and ghost skull. UI: dark panels with bronze-gold frames, icons painted in code. All sounds are synthesised (`SoundSynth`).

## 12. Leaderboard score
`score = survival seconds × 1000 + kills`, sorted descending (leaderboard `best_runs`).
