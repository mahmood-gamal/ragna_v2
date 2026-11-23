using System.Numerics;

namespace Game.Core.Map;

public enum CellShape
{
    /// <summary>A full ground block (one level tall) at the top of its column.</summary>
    Block,
    /// <summary>A ground block buried under another one. Its top is never seen, so it has none.</summary>
    Fill,
    /// <summary>A ground ramp rising one level toward its facing direction.</summary>
    Ramp,
    /// <summary>A full water block below the surface.</summary>
    WaterBlock,
    /// <summary>The top water block, slightly lower than a full level.</summary>
    WaterSurface,
}

/// <summary>
/// One grid cell to place. QuarterTurns rotates counter-clockwise around +Y (seen from above);
/// 0 means the shape's high edge faces north (-Z).
/// </summary>
public readonly record struct LayoutCell(int X, int Y, int Z, char TileCode, CellShape Shape, int QuarterTurns);

/// <summary>
/// Expands a <see cref="MapDefinition"/> into stacked grid cells, and answers geometry questions
/// (surface height, world position) in the same units as the GridMap.
/// </summary>
public static class MapLayout
{
    /// <summary>Horizontal size of one cell in world units.</summary>
    public const float CellSize = 1f;

    /// <summary>Vertical size of one level in world units. Ramps rise one level per cell (about 27°).</summary>
    public const float LevelHeight = 0.5f;

    public static IReadOnlyList<LayoutCell> Build(MapDefinition map)
    {
        var cells = new List<LayoutCell>();
        for (int z = 0; z < map.Depth; z++)
        {
            for (int x = 0; x < map.Width; x++)
            {
                var cell = map.At(x, z);
                var tile = map.Tiles[cell.TileCode];
                int top = cell.Height - 1;

                if (tile.Kind == TileKind.Water)
                {
                    for (int y = 0; y < top; y++)
                        cells.Add(new LayoutCell(x, y, z, cell.TileCode, CellShape.WaterBlock, 0));
                    cells.Add(new LayoutCell(x, top, z, cell.TileCode, CellShape.WaterSurface, 0));
                    continue;
                }

                for (int y = 0; y < top; y++)
                    cells.Add(new LayoutCell(x, y, z, cell.TileCode, CellShape.Fill, 0));

                cells.Add(cell.IsSlope
                    ? new LayoutCell(x, top, z, cell.TileCode, CellShape.Ramp, QuarterTurns(cell.Slope))
                    : new LayoutCell(x, top, z, cell.TileCode, CellShape.Block, 0));
            }
        }
        return cells;
    }

    public static int QuarterTurns(SlopeDirection direction) => direction switch
    {
        SlopeDirection.North => 0,
        SlopeDirection.West => 1,
        SlopeDirection.South => 2,
        SlopeDirection.East => 3,
        _ => 0,
    };

    /// <summary>Walkable surface height at a cell's center (ramps report their midpoint).</summary>
    public static float SurfaceHeight(MapCell cell) =>
        cell.IsSlope ? (cell.Height - 0.5f) * LevelHeight : cell.Height * LevelHeight;

    /// <summary>World position of a cell's center, on its surface.</summary>
    public static Vector3 CellCenter(MapDefinition map, GridPoint point) =>
        new((point.X + 0.5f) * CellSize, SurfaceHeight(map.At(point.X, point.Z)), (point.Z + 0.5f) * CellSize);
}
