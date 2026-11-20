# Map and tile format

Terrain is generated at startup from JSON: `data/tiles.json` (tile catalog) and `data/maps/*.json` (layout).
`Main` (in `scenes/main.tscn`) picks the files through its `MapPath`, `TileCatalogPath` and `SettingsPath` exports.

## Units

| | World units |
|---|---|
| Cell width/depth | 1.0 |
| One height level | 0.5 |
| Ramp | rises 1 level over 1 cell (about 27°) |

A height difference of 1 level or more without a ramp is a **cliff**: the navmesh doesn't cross it.

## Tile catalog (`data/tiles.json`)

```jsonc
{ "tiles": [
  { "code": "g", "name": "grass", "kind": "ground", "topColor": "#6a9f3e", "sideColor": "#7b5b3a" },
  { "code": "w", "name": "water", "kind": "water",  "topColor": "#3a7fc0" }
] }
```

- `code`: one lowercase letter, used in map rows.
- `kind`: `ground` (walkable blocks and ramps) or `water` (not walkable; clicks on it walk you to the shore).
- `topColor` / `sideColor`: drive the generated 16×16 placeholder textures.
- `topTexture` / `sideTexture` (optional): `res://` paths to real PNGs. Tops map one texture per cell;
  sides map one cell's height (0.5) to the **top half** of the texture. Textures use nearest filtering.

## Map (`data/maps/*.json`)

```jsonc
{
  "name": "Meadow Field",
  "spawn": { "x": 24, "z": 30 },
  "rows": [
    "r3 r3 r3",
    "r3 g1 g2n",   // row index = z (grows south), token index = x (grows east)
    "r3 w1 g1"
  ]
}
```

Tokens, separated by spaces:

| Token | Meaning |
|---|---|
| `g1` | tile `g`, flat surface at level 1 (heights 1–32) |
| `g2n` | tile `g` **ramp** from level 1 up to level 2, high edge facing **n**orth (`n`/`e`/`s`/`w`) |
| `w1` | water column whose surface is at level 1 (slightly below it) |

Ramp rules:
- The neighbor on the low side should be at `height - 1` and the neighbor on the high side at `height`.
- Make ramps **at least 2 cells wide**. The navmesh is shrunk by the agent radius (0.25) along every edge.

The spawn must be on a ground tile. North is −Z in Godot.
