# CLAUDE.md — Ragnarok-style Godot game

## Project
Single-player, top-down game in the style of Ragnarok Online, built in Godot 4.x (latest stable) with C# (.NET). No GDScript.

## Visual style
- 3D world, 2D characters: players, NPCs and monsters are Sprite3D/AnimatedSprite3D billboards (Y-billboard so they stay upright).
- Sprites have 8 facing directions; choose the frame from the angle between the character's facing and the camera.
- Terrain is built with GridMap from a tile-based MeshLibrary (flat tiles, slopes, cliffs, water).
- Camera fixed at about a 45° pitch, rotates around the player in 45° steps (Q/E), zooms with the mouse wheel within limits.
- Low-poly textured environment with nearest-filtered (pixel) textures. Soft directional light plus a blob shadow under each sprite.

## Gameplay (vertical slice)
- Real-time combat. Click-to-move with pathfinding on a NavigationRegion3D; holding the mouse button keeps moving toward the cursor.
- Click a monster to auto-path into range and auto-attack until it dies (RO-style). Attack speed comes from stats.
- Stats: STR/AGI/VIT/INT/DEX/LUK, HP/SP, base level, EXP. Stat points on level-up.
- One map, 2 monster types with simple AI (idle wander, aggro radius, chase, attack, leash back to spawn), and respawn timers.
- Drops: items fall on the ground and are picked up by clicking them; a basic grid inventory.
- Floating damage numbers, HP bars over targets, and a HUD (HP/SP/EXP bars, a message log).
- Save/load to a local JSON file (player stats, inventory, position, dialogue flags).

## Out of scope for now (design for it, don't build it)
- Job classes, job levels and skills. Keep stats and combat calculations extensible so classes and skills can be added later without rewrites.
- Multiplayer or networking of any kind.

## Dialogue scenes (Fire Emblem style)
- Talking to an NPC or entering a story trigger opens a full-screen dialogue scene on a CanvasLayer above the world. The world pauses.
- Large bust portraits in left and right slots (4 available for group scenes). The active speaker is at full brightness; the others are dimmed and slightly scaled down.
- Swappable expressions per portrait (neutral, happy, angry, sad, surprised); portraits can be flipped horizontally and slide or fade in and out.
- A bottom text box with a name plate tab for the speaker.
- Typewriter reveal at a configurable speed. Click or Enter completes the line, then advances; Ctrl skips; a log shows the scene's history.
- Background is the dimmed, blurred world or a full-screen image, set per scene.
- Optional choices (2–3) that set flags or branch.
- Data-driven scripts (JSON or a custom Resource) with commands: enter(character, slot), exit, expression, say(speaker, text), choice, set_flag, if_flag, background, wait. A new scene needs no code.

## Architecture rules
- Game logic (stats, combat calculations, inventory, AI decisions, dialogue runner, save data) lives in plain C# classes in `scripts/core` with no Godot dependency. Nodes are thin adapters.
- A separate xUnit test project covers the core logic.
- Data-driven: monsters, items, stats and dialogue live in .tres Resources or JSON, never hardcoded.
- Signals/events for UI updates. No god objects or singleton sprawl; autoloads only for truly global services (save, game state).
- Folder layout: `/scenes`, `/scripts/{core,gameplay,ui,dialogue}`, `/data`, `/assets`, `/tests`.
- Use modern C# (file-scoped namespaces, records for data, nullable enabled).

## Working with the Godot editor
- You can't see the editor. Prefer building node trees in code or keep .tscn files small and simple when you edit them by hand.
- Never hand-edit `.import` files or the `.godot/` folder.
- When a step really needs the editor (e.g. baking a navmesh, painting a GridMap), stop and give me short click-by-click instructions.

## Assets
- Placeholder art only: generated sprite sheets (8 directions × idle/walk/attack) and simple bust portraits with a tint or symbol per expression.
- Document the expected sprite sheet layout and portrait size, anchor point and naming (`assets/portraits/{character}/{expression}.png`) so real art can be swapped in.

## Workflow
- Work milestone by milestone. Plan first, then implement, then stop so I can test in the editor.
- Before saying a milestone is done: `dotnet build` passes, `dotnet test` passes, and `godot --headless --build-solutions --quit` reports no errors.
- Commit at the end of each milestone with a clear message.
- Ask before adding any plugin, NuGet package or addon.
- Explain non-obvious Godot decisions in one or two lines.

## Milestones
- M1 camera + terrain + click-to-move
- M2 billboard sprites with 8-direction facing
- M3 monsters + real-time combat + damage numbers
- M4 drops + inventory + HUD + save/load
- M5 dialogue scene system + one sample NPC conversation (2 characters, expressions, a choice)
