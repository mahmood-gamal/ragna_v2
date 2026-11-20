# Sprite sheet format

Characters are `Sprite3D` billboards (Y-billboard, so they stay upright) driven by `DirectionalSprite`.
Each character has a sheet PNG plus a JSON description in `data/sprites/{id}.json`.

## Sheet layout

- One cell per frame, all the same size (`frameWidth` × `frameHeight`).
- **Rows:** each animation is a block of **8 rows**, one per direction, in this order:

  | Row in block | 0 | 1 | 2 | 3 | 4 | 5 | 6 | 7 |
  |---|---|---|---|---|---|---|---|---|
  | Facing (on screen) | S | SW | W | NW | N | NE | E | SE |

  S faces the viewer, N shows the back, W faces screen-left.
  Blocks stack top to bottom in the order the animations are listed in the JSON.
- **Columns:** frames left to right. The sheet is as wide as the longest animation; shorter ones leave the rest empty.

So with `idle` (4), `walk` (8) and `attack` (6), the sheet is 8 columns × 24 rows:
rows 0–7 idle, 8–15 walk, 16–23 attack.

## JSON

```jsonc
{
  "texture": "res://assets/sprites/player/player.png",
  "frameWidth": 48,
  "frameHeight": 64,
  "anchorX": 24,      // pixel (from the frame's top-left) that sits on the ground; default bottom center
  "anchorY": 61,
  "pixelSize": 0.026, // world units per pixel: 64 px × 0.026 ≈ 1.66 units tall
  "animations": [
    { "name": "idle",   "frames": 4, "fps": 4 },
    { "name": "walk",   "frames": 8, "fps": 10 },
    { "name": "attack", "frames": 6, "fps": 12, "loop": false }
  ]
}
```

Animation names used by code: `idle` and `walk` (required for anything that moves) and `attack` (one-shot, M3).
The walk cycle speeds up with move speed (`ActorAnimation.WalkReferenceSpeed`).

## Art guidelines

- Transparent background. Alpha is cut at 50% (no semi-transparent edges), so keep edges hard.
- Textures import lossless without mipmaps (set in `project.godot` `[importer_defaults]`) and render with nearest filtering.
- Don't draw a ground shadow; a blob shadow decal is added under every character.

## Placeholders

`tools/ArtGen/GeneratePlaceholderArt.cs` writes the placeholder sheets for the player and the two monsters:

```
dotnet run --file tools/ArtGen/GeneratePlaceholderArt.cs
```

To use real art, replace the PNG with one in the same layout, or point `texture` at a new file and update
the frame size, anchor and animation frame counts to match.
