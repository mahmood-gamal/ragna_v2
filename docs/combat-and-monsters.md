# Stats, combat and monsters

All rules live in `scripts/core` (no Godot) and are unit-tested. Nodes in `scripts/gameplay/Actors` only adapt them.

## Stats

`StatSheet` = level + base stats (STR/AGI/VIT/INT/DEX/LUK) + keyed `StatBonus` sources, cached as `DerivedStats`.
Combat only reads `DerivedStats`. Equipment, job classes, skills and buffs plug in by adding a bonus source
(`sheet.SetBonus("weapon", …)`) or a whole new `IStatFormulas`.

| Derived | Formula (`DefaultStatFormulas`) |
|---|---|
| Max HP | `(40 + 12·level) · (1 + VIT/100)` |
| Max SP | `(10 + 2·level) · (1 + INT/100)` |
| ATK | `STR + (STR/10)² + DEX/5 + LUK/5`, max = min + 10% |
| DEF | `VIT/2` |
| HIT / FLEE | `level + DEX` / `level + AGI` |
| Crit | `1% + 0.3%·LUK` |
| Attack delay | `baseAttackDelay · (1 − (0.4·AGI + 0.1·DEX)/100)`, min 0.25 s |
| Regen (every 6 s) | HP `maxHp/200 + VIT/5` (≥ 1), SP `1 + maxSp/100 + INT/6` |

Basic attack (`CombatCalculator`): critical → always lands, ignores DEF, ×1.4. Otherwise hit chance is
`80% + HIT − FLEE` (5–95%), damage = roll(ATK) − DEF, minimum 1.

## Progression

EXP to level up: `round(base · growth^(level−1))` (`data/config/game_settings.json` → `progression`).
Reaching level L grants `L/5 + 3` stat points; raising a stat from v costs `(v−1)/10 + 2`.
Level-ups fully heal. `PlayerCharacter.TryRaiseStat` spends points (the UI comes in M4).

## Monster data (`data/monsters/{id}.json`)

| Field | Meaning |
|---|---|
| `id`, `name`, `sprite` | id used by map spawns; display name; sprite sheet JSON |
| `level`, `baseStats` | feed the stat formulas (hit, flee, crit, attack speed) |
| `maxHp`, `atk` `[min,max]`, `def` | optional authored values that override the formulas |
| `baseAttackDelay`, `moveSpeed`, `attackRange` | seconds, units/s, units (center to center) |
| `behavior` | `aggressive`, `aggroRadius`, `leashRadius`, `wanderRadius`, `idleMin`, `idleMax` |
| `expReward`, `respawnSeconds` | |
| `collisionRadius`, `collisionHeight` | click/physics capsule |
| `drops` | `[{ "item", "chance" (0–1), "min", "max" }]` (used from M4) |

## AI (`MonsterBrain`)

Idle ⇄ Wander (random point within `wanderRadius` of the spawn) → Chase when the player enters `aggroRadius`
(aggressive only) or when hit (any monster) → Attack in range → Return to spawn when the player dies or the
monster is dragged past `leashRadius`. Arriving home resets it and restores its HP.

## Spawns (map JSON)

```jsonc
"monsters": [ { "monster": "jelly", "x": 8, "z": 14, "radius": 4, "count": 4 } ]
```

Each monster respawns `respawnSeconds` after death at a random navmesh point inside its area.
