using System.Text.Json;
using System.Text.RegularExpressions;

namespace Game.Core.Map;

/// <summary>
/// Parses map JSON. Each row is a space-separated list of tokens:
/// <c>{tile}{height}</c> for flat cells (e.g. <c>g1</c>), <c>{tile}{height}{n|e|s|w}</c> for slopes
/// whose high edge faces that direction (e.g. <c>g2n</c>), and water tiles use their own code (e.g. <c>w1</c>).
/// </summary>
public static partial class MapParser
{
    public const int MaxHeight = 32;

    [GeneratedRegex(@"^([a-z])(\d{1,2})([nesw]?)$")]
    private static partial Regex TokenRegex();

    public static MapDefinition Parse(string json, TileCatalog tiles)
    {
        MapFile? file;
        try
        {
            file = JsonSerializer.Deserialize<MapFile>(json, JsonDefaults.Options);
        }
        catch (JsonException ex)
        {
            throw new MapFormatException($"Map JSON is invalid: {ex.Message}", ex);
        }

        if (file?.Rows is not { Count: > 0 } rows)
            throw new MapFormatException("Map has no rows.");

        var parsedRows = rows.Select((row, z) => ParseRow(row, z, tiles)).ToList();
        int width = parsedRows[0].Length;
        if (width == 0)
            throw new MapFormatException("Map row 0 is empty.");
        for (int z = 1; z < parsedRows.Count; z++)
        {
            if (parsedRows[z].Length != width)
                throw new MapFormatException($"Map row {z} has {parsedRows[z].Length} cells; expected {width}.");
        }

        var cells = parsedRows.SelectMany(r => r).ToArray();
        var spawn = new GridPoint(file.Spawn?.X ?? width / 2, file.Spawn?.Z ?? parsedRows.Count / 2);
        var monsterSpawns = file.Monsters ?? [];
        var npcs = file.Npcs ?? [];
        var triggers = file.Triggers ?? [];
        var map = new MapDefinition(file.Name ?? "Unnamed", width, parsedRows.Count, cells, spawn, tiles, monsterSpawns, npcs, triggers);

        if (!map.InBounds(spawn.X, spawn.Z))
            throw new MapFormatException($"Spawn ({spawn.X}, {spawn.Z}) is outside the map.");
        var spawnCell = map.At(spawn.X, spawn.Z);
        if (tiles[spawnCell.TileCode].Kind != TileKind.Ground)
            throw new MapFormatException($"Spawn ({spawn.X}, {spawn.Z}) is not on ground.");

        foreach (var ms in monsterSpawns)
        {
            if (string.IsNullOrWhiteSpace(ms.Monster))
                throw new MapFormatException("A monster spawn has no monster id.");
            if (!map.InBounds(ms.X, ms.Z))
                throw new MapFormatException($"Monster spawn '{ms.Monster}' at ({ms.X}, {ms.Z}) is outside the map.");
            if (ms.Count < 1 || ms.Radius < 0)
                throw new MapFormatException($"Monster spawn '{ms.Monster}' needs count >= 1 and radius >= 0.");
        }

        foreach (var npc in npcs)
        {
            if (string.IsNullOrWhiteSpace(npc.Id) || string.IsNullOrWhiteSpace(npc.Sprite) || string.IsNullOrWhiteSpace(npc.Dialogue))
                throw new MapFormatException("An NPC needs an id, a sprite and a dialogue.");
            if (!map.InBounds(npc.X, npc.Z))
                throw new MapFormatException($"NPC '{npc.Id}' at ({npc.X}, {npc.Z}) is outside the map.");
        }
        foreach (var t in triggers)
        {
            if (string.IsNullOrWhiteSpace(t.Id) || string.IsNullOrWhiteSpace(t.Dialogue))
                throw new MapFormatException("A story trigger needs an id and a dialogue.");
            if (!map.InBounds(t.X, t.Z) || t.Radius <= 0)
                throw new MapFormatException($"Story trigger '{t.Id}' must be inside the map with radius > 0.");
        }

        return map;
    }

    private static MapCell[] ParseRow(string row, int z, TileCatalog tiles)
    {
        var tokens = row.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var cells = new MapCell[tokens.Length];
        for (int x = 0; x < tokens.Length; x++)
            cells[x] = ParseToken(tokens[x], x, z, tiles);
        return cells;
    }

    public static MapCell ParseToken(string token, int x, int z, TileCatalog tiles)
    {
        var match = TokenRegex().Match(token);
        if (!match.Success)
            throw new MapFormatException($"Bad map token '{token}' at ({x}, {z}).");

        char code = match.Groups[1].Value[0];
        if (!tiles.TryGet(code, out var tile))
            throw new MapFormatException($"Unknown tile code '{code}' at ({x}, {z}).");

        int height = int.Parse(match.Groups[2].Value);
        if (height < 1 || height > MaxHeight)
            throw new MapFormatException($"Height {height} at ({x}, {z}) must be between 1 and {MaxHeight}.");

        var slope = match.Groups[3].Value switch
        {
            "n" => SlopeDirection.North,
            "e" => SlopeDirection.East,
            "s" => SlopeDirection.South,
            "w" => SlopeDirection.West,
            _ => SlopeDirection.None,
        };
        if (slope != SlopeDirection.None && tile.Kind == TileKind.Water)
            throw new MapFormatException($"Water tile at ({x}, {z}) cannot be a slope.");

        return new MapCell(code, height, slope);
    }

    private sealed record MapFile(string? Name, SpawnEntry? Spawn, List<string>? Rows, List<SpawnDefinition>? Monsters,
        List<NpcDefinition>? Npcs, List<StoryTriggerDefinition>? Triggers);

    private sealed record SpawnEntry(int X, int Z);
}
