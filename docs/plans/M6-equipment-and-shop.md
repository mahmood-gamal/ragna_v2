# M6 plan: equipment, zeny and a shop NPC (approved 2026-11-23, built 2026-11-24)

Built as planned. Deviations: the shop window pauses the world (the plan said it wouldn't); the `shop`
command ends the conversation rather than resuming it afterwards; equipment uses one `"equipment"` bonus
source instead of one per slot. The final formats are in `docs/items-and-saves.md`.

## Goal

Give the loop from M3/M4 something to spend on. Monsters drop zeny and gear. Equipping a weapon or armor changes your stats through the existing `StatBonus` sources. An NPC sells potions and starter gear and buys your loot. All of it is data-driven and saved.

Job classes and skills stay out of scope. Equipment only plugs into `StatSheet.SetBonus("equip:<slot>", …)`, the same hook classes and skills will use later.

## Player-facing result

- An **Equipment** window (key **U**, since Q/E already rotate the camera) with 5 slots: Weapon, Shield, Armor, Headgear, Accessory.
- Double-clicking gear in the inventory equips it, and double-clicking an equipped slot puts it back in the bag. Dragging gear onto a matching slot also works.
- The stats window shows the totals with the equipment bonus in a second color (for example `ATK 24 + 8`).
- Item tooltips show the slot, the bonuses, the required level and the sell price.
- A **zeny** counter in the inventory window. Monsters drop zeny as a ground pile you click to pick up, like any other item.
- **Merchant Oda** near the village. Clicking them opens a short dialogue that ends with a `shop` command, which opens a Buy/Sell window. Buy takes a quantity; Sell lists sellable bag items, and equipped items can't be sold.
- The weapon can change attack speed (a dagger is fast, a club is slow), which shows the speed coming from stats and gear.

## Core (`scripts/core`, no Godot, unit-tested)

| File | Contents |
|---|---|
| `Items/ItemCatalog.cs` (changed) | `ItemDefinition` gains `Price`, `Equip?` (`EquipSlot Slot, StatBonus Bonus, int RequiredLevel`). Parse rules: equipment needs `equip`, others must not have it. Sell price = `Price / 2`. |
| `Items/Equipment.cs` (new) | `EquipSlot` enum, `Equipment` class: `Equip(Inventory, slot index, ItemCatalog, level)` returns an `EquipOutcome` (Equipped, WrongType, LevelTooLow, BagFull for the swap), `Unequip(EquipSlot, Inventory)`, `Changed` event, `TotalBonus`. Swapping returns the old piece to the bag slot the new one came from. |
| `Items/Wallet.cs` (new) | Zeny with `Add`, `TrySpend`, a cap (`int.MaxValue` guard) and `Changed`. |
| `Items/Shop.cs` (new) | `ShopDefinition` (id, stock list), `ShopService.Buy(item, qty, wallet, inventory)` / `Sell(slot, qty, …)` with outcomes (NotEnoughZeny, BagFull, NotSellable). Buying is all-or-nothing. |
| `Stats/` | No change. A weapon's speed is expressed as `AttackDelayPercent` in its bonus (positive is faster: a knife +10, a club −15), so combat still only reads `DerivedStats`. |
| `Actors/ActorDefinitions.cs` | `DropEntry` gains an optional `zeny: [min, max]` entry kind (`{ "zeny": [5, 12], "chance": 1 }`). |
| `Session/SaveData.cs` | Version 2: adds `Zeny` and `Equipment` (slot → item id). A version 1 save loads with 0 zeny and nothing equipped (migration tested). |
| `Dialogue/` | New command `shop` with `shop: "<shopId>"`. The runner raises it as an event and resumes when the shop closes. The parser validates it like the other commands. |

## Godot side

| File | Contents |
|---|---|
| `scripts/ui/EquipmentWindow.cs` (new) | Built in code like `InventoryWindow`: 5 `InventorySlot`-style slots around a silhouette. Listens to `Equipment.Changed`. |
| `scripts/ui/ShopWindow.cs` (new) | Buy/Sell tabs, quantity spin box, total, zeny after purchase. Pauses nothing (the dialogue scene is already closed when it opens), but player clicks on the world are blocked while it's open. |
| `scripts/ui/ItemTooltip.cs` (new) | Shared tooltip for inventory, equipment and shop slots. |
| `scripts/ui/InventoryWindow.cs`, `StatsWindow.cs`, `Hud.cs` | Zeny line, bonus column, the new key binding. |
| `scripts/gameplay/Actors/PlayerCharacter.cs` | Owns `Equipment` and `Wallet`, applies `equip:*` bonuses, saves and loads them. |
| `scripts/gameplay/Items/GroundItem.cs` | A zeny pile variant (coin icon, amount label). |
| `scripts/dialogue/DialogueScene.cs`, `Main.cs` | Route the `shop` event to the shop window. |
| `project.godot` | `toggle_equipment` (U). |

## Data

- `data/items/items.json`: price on every item; new gear: Knife, Club, Wooden Buckler, Cotton Shirt, Leather Cap, Clover Charm (+LUK). Placeholder icons from `tools/ArtGen`.
- `data/shops/village_merchant.json`: stock list.
- `data/maps/field01.json`: Merchant Oda NPC; `data/dialogue/merchant.json` (greeting → `shop`).
- `data/monsters/*.json`: zeny drops; shroomlings get a small chance at Leather Cap.
- `assets/portraits/merchant/*`: placeholders. The merchant only uses its portrait in the greeting.
- `docs/items-and-saves.md` and `docs/dialogue-format.md` updated (equipment fields, shop command, save v2).

## Tests (xUnit)

Equip/unequip/swap, level and slot checks, bag-full swap failure, bonus totals reaching `DerivedStats`, weapon attack speed, wallet bounds, buy/sell outcomes and all-or-nothing buying, catalog parse errors for bad equipment, `shop` command parsing, save v1 → v2 migration, shipped shop and item files valid (like `ShippedDialogueTests`).

## Decisions I'd like you to confirm

1. **Key U** for the equipment window.
2. **Zeny on the ground** to click (RO-style) rather than added automatically on kill.
3. Equipped items **don't take bag slots**.
4. No durability, refining or cards. They stay future work.

## Done when

`dotnet build`, `dotnet test` and the Godot headless build pass, the flow (kill → pick up gear and zeny → equip → see stats change → buy and sell at Oda → save → load) works in a probe run, and it's committed on `develop`.
