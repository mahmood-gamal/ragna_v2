# Items, inventory, HUD and saves

## Items (`data/items/items.json`)

```jsonc
{ "id": "red_potion", "name": "Red Potion", "type": "consumable",   // consumable | etc | equipment
  "description": "Restores 40 HP.", "icon": "res://assets/items/red_potion.png",
  "maxStack": 99, "effect": { "healHp": 40, "healSp": 0 } }
```

Icons are 32×32 PNGs with transparent backgrounds (placeholders come from `tools/ArtGen`).
Monsters list drops as `{ "item", "chance" (0–1), "min", "max" }`. Each entry is rolled on its own when
the player kills the monster. Drops pop out onto the navmesh and vanish after 60 s (blinking for the last 5).

## Inventory

A 6×4 grid (`Game.Core.Items.Inventory`). Pickups fill existing stacks first, then empty slots. If the
inventory is full, the rest stays on the ground. In the window (I): drag a slot onto another to move, merge
or swap, and double-click or right-click a consumable to use it. Hover a slot for its name and description.

## HUD

Built in code under `scripts/ui` on a CanvasLayer: status (HP/SP/EXP), message log, inventory (I),
character window (C: spend stat points with +), and a key hint line. Panels update from core events.

## Save / load

F5 saves and F9 loads. The file is `user://savegame.json`, which on Windows is
`%APPDATA%\Godot\app_userdata\Ragnarok Style\savegame.json`. It's readable JSON:

| Field | |
|---|---|
| `version` | save format version (1); newer files are refused |
| `savedAt`, `map` | |
| `player` | name, level, exp, statPoints, baseStats, hp, sp, position |
| `inventory` | `[{ slot, item, count }]` |
| `flags` | dialogue/story flags `{ name: bool }` |

Monsters and ground items are not saved. Writes go to a temp file first, then get renamed.
`GameState` (flags) and `SaveService` (file IO) are the only autoloads.
