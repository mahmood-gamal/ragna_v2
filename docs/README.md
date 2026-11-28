# Project docs

| Doc | Covers |
|---|---|
| [map-format.md](map-format.md) | Terrain tiles, map rows, heights and ramps |
| [sprite-format.md](sprite-format.md) | 8-direction sprite sheet layout, anchor, placeholder generator |
| [combat-and-monsters.md](combat-and-monsters.md) | Stat formulas, combat, progression, monster data and AI |
| [items-and-saves.md](items-and-saves.md) | Items, equipment, zeny, drops, shops, inventory, HUD, save file |
| [dialogue-format.md](dialogue-format.md) | Dialogue scripts, NPCs, story triggers, portrait spec |

## Layout

- `scripts/core`: game rules with no Godot dependency (`Game.Core.csproj`), tested by `tests/Game.Core.Tests`.
- `scripts/gameplay`, `scripts/ui`, `scripts/dialogue`: Godot nodes that adapt the core to the engine.
- `data`: everything tunable (maps, tiles, monsters, items, player, dialogue, settings).
- `assets`: art. Placeholders are regenerated with `dotnet run --file tools/ArtGen/GeneratePlaceholderArt.cs`.

## Controls

Left click: move, attack a monster, pick up an item or talk to an NPC (hold to keep walking toward the cursor) ·
Space: pick up the closest item nearby (one per press) · hold Alt: show and highlight every item on the ground ·
Q / E: rotate camera · Wheel: zoom · I: inventory · U: equipment · C: character / stat points · F5 / F9: save / load ·
In dialogue: click or Enter, hold Ctrl to skip, L for the log, 1–9 to pick a choice. In a shop: Esc closes.

## Checks

```
dotnet build RagnarokStyle.sln
dotnet test
Godot_v4.7.2-stable_mono_win64_console.exe --headless --path . --build-solutions --quit
```
