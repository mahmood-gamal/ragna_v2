# Items, equipment, shops, HUD and saves

## Items (`data/items/items.json`)

```jsonc
{ "id": "red_potion", "name": "Red Potion", "type": "consumable",   // consumable | etc | equipment
  "description": "Restores 40 HP.", "icon": "res://assets/items/red_potion.png",
  "maxStack": 99, "price": 40, "effect": { "healHp": 40, "healSp": 0 } }
```

Icons are 32×32 PNGs with transparent backgrounds (placeholders come from `tools/ArtGen`).
`price` is what shops charge, and they buy items back for half. An item with no price can't be sold.

### Equipment

```jsonc
{ "id": "club", "name": "Club", "type": "equipment", "price": 260, "icon": "res://assets/items/club.png",
  "equip": { "slot": "weapon", "requiredLevel": 3, "atk": 14, "aspd": -15 } }
```

| `equip` field | |
|---|---|
| `slot` | `weapon` \| `shield` \| `armor` \| `headgear` \| `accessory` (required) |
| `requiredLevel` | base level needed to put it on (default 1) |
| `atk`, `def`, `maxHp`, `maxSp`, `hit`, `flee` | flat bonuses |
| `crit` | percentage points of crit chance |
| `aspd` | percent faster attacks (negative is slower) |
| `str` … `luk` | base stat bonuses |

Equipment always stacks to 1. An `equip` block on a non-equipment item, or equipment without one, fails to load.
While worn, the item's bonus is one `StatBonus` source (`"equipment"`) on the player's `StatSheet`, so combat
only ever reads `DerivedStats`. Job classes and skills will plug in the same way.

## Drops

Monsters list drops as `{ "item", "chance" (0–1), "min", "max" }`. Each entry is rolled on its own when the
player kills the monster. Zeny is a separate block, `"zeny": { "min": 2, "max": 6, "chance": 0.8 }`, and drops as
a coin pile you click to pick up. Drops pop out onto the navmesh and vanish after 60 s (blinking for the last 5).

Hold **Alt** to show every drop's name and highlight it (brighter and larger). Press **Space** to walk to the
closest drop within 3.5 units and pick it up: one item per press (`NearbyPickup.Closest` in core).

## Inventory and equipment windows

A 6×4 grid (`Game.Core.Items.Inventory`). Pickups fill existing stacks first, then empty slots. If the
inventory is full, the rest stays on the ground. In the window (I):
- drag a slot onto another to move, merge or swap;
- double-click or right-click to use a consumable or equip gear;
- hover for details (bonuses, level requirement, sell price).

The window also shows your zeny.

The equipment window (U) has one row per slot. Equipped items don't take bag slots.
- **Put on:** drag gear onto its row, or double-click it in the bag. Swapping puts the old piece into the
  bag slot the new one came from, so a swap never needs free space.
- **Take off:** double-click or right-click a row, or drag it onto a bag cell. This fails if the bag is full.

## Shops (`data/shops/{id}.json`)

```jsonc
{ "id": "village_merchant", "name": "Oda's Wares", "stock": ["red_potion", "knife"] }
```

A dialogue opens a shop with `{ "cmd": "shop", "shop": "village_merchant" }` (see dialogue-format.md).
- **Opening:** the shop window pauses the world. Esc or Close shuts it.
- **Buy:** set a quantity per row. A purchase happens only if you can afford all of it and it all fits in
  the bag.
- **Sell:** lists every sellable item in the bag. Worn items are never listed.

`ShippedItemDataTests` checks that every shop, shop command, drop and icon points at something real.

## HUD

Built in code under `scripts/ui` on a CanvasLayer. Panels update from core events:
- status (HP/SP/EXP);
- message log;
- inventory (I) and equipment (U);
- character window (C): spend stat points with +, gear bonuses shown in green;
- the shop window;
- a key hint line.

## Save / load

F5 saves and F9 loads. The file is `user://savegame.json`, which on Windows is
`%APPDATA%\Godot\app_userdata\Ragnarok Style\savegame.json`. It's readable JSON:

| Field | |
|---|---|
| `version` | save format version (2); newer files are refused |
| `savedAt`, `map` | |
| `player` | name, level, exp, statPoints, baseStats, hp, sp, position |
| `inventory` | `[{ slot, item, count }]` |
| `flags` | dialogue/story flags `{ name: bool }` |
| `zeny` | (v2) |
| `equipment` | (v2) `{ "weapon": "knife", … }` |

Version 1 saves still load, with 0 zeny and nothing equipped. Monsters and ground items are not saved.
Writes go to a temp file first, then get renamed. `GameState` (flags) and `SaveService` (file IO) are the
only autoloads.
