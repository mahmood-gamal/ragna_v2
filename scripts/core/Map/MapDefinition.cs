namespace Game.Core.Map;

public enum SlopeDirection
{
    None,
    North,
    East,
    South,
    West,
}

/// <summary>
/// One map cell as written in the map file. Height is the number of half-unit levels of the surface;
/// for a slope it is the level of the high edge, which faces <see cref="Slope"/>.
/// </summary>
public readonly record struct MapCell(char TileCode, int Height, SlopeDirection Slope = SlopeDirection.None)
{
    public bool IsSlope => Slope != SlopeDirection.None;
}

public readonly record struct GridPoint(int X, int Z);

/// <summary>A parsed map. Cells are row-major: X grows east (columns), Z grows south (rows).</summary>
public sealed class MapDefinition
{
    private readonly MapCell[] _cells;

    public MapDefinition(string name, int width, int depth, MapCell[] cells, GridPoint spawn, TileCatalog tiles,
        IReadOnlyList<SpawnDefinition>? monsterSpawns = null, IReadOnlyList<NpcDefinition>? npcs = null,
        IReadOnlyList<StoryTriggerDefinition>? triggers = null)
    {
        if (cells.Length != width * depth)
            throw new ArgumentException("Cell count does not match width × depth.", nameof(cells));
        Name = name;
        Width = width;
        Depth = depth;
        _cells = cells;
        Spawn = spawn;
        Tiles = tiles;
        MonsterSpawns = monsterSpawns ?? [];
        Npcs = npcs ?? [];
        Triggers = triggers ?? [];
    }

    public string Name { get; }
    public int Width { get; }
    public int Depth { get; }
    public GridPoint Spawn { get; }
    public TileCatalog Tiles { get; }
    public IReadOnlyList<SpawnDefinition> MonsterSpawns { get; }
    public IReadOnlyList<NpcDefinition> Npcs { get; }
    public IReadOnlyList<StoryTriggerDefinition> Triggers { get; }

    public bool InBounds(int x, int z) => x >= 0 && z >= 0 && x < Width && z < Depth;

    public MapCell At(int x, int z) =>
        InBounds(x, z) ? _cells[z * Width + x] : throw new ArgumentOutOfRangeException($"({x}, {z}) is outside the map.");
}
