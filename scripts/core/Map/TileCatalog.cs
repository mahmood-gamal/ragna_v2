using System.Diagnostics.CodeAnalysis;
using System.Text.Json;

namespace Game.Core.Map;

public sealed class TileCatalog
{
    private readonly Dictionary<char, TileDefinition> _tiles;

    public TileCatalog(IEnumerable<TileDefinition> tiles)
    {
        _tiles = new Dictionary<char, TileDefinition>();
        foreach (var tile in tiles)
        {
            if (!_tiles.TryAdd(tile.Code, tile))
                throw new MapFormatException($"Duplicate tile code '{tile.Code}'.");
        }
    }

    public IReadOnlyCollection<TileDefinition> All => _tiles.Values;

    public bool TryGet(char code, [MaybeNullWhen(false)] out TileDefinition tile) => _tiles.TryGetValue(code, out tile);

    public TileDefinition this[char code] =>
        _tiles.TryGetValue(code, out var tile) ? tile : throw new KeyNotFoundException($"Unknown tile code '{code}'.");

    public static TileCatalog Parse(string json)
    {
        TileCatalogFile? file;
        try
        {
            file = JsonSerializer.Deserialize<TileCatalogFile>(json, JsonDefaults.Options);
        }
        catch (JsonException ex)
        {
            throw new MapFormatException($"Tile set JSON is invalid: {ex.Message}", ex);
        }

        if (file?.Tiles is not { Count: > 0 } entries)
            throw new MapFormatException("Tile set has no tiles.");

        var tiles = entries.Select(e =>
        {
            if (string.IsNullOrEmpty(e.Code) || e.Code.Length != 1 || !char.IsAsciiLetterLower(e.Code[0]))
                throw new MapFormatException($"Tile code '{e.Code}' must be a single lowercase letter.");
            return new TileDefinition(e.Code[0], e.Name ?? e.Code, e.Kind, e.TopColor ?? "#ff00ff",
                e.SideColor ?? e.TopColor ?? "#ff00ff", e.TopTexture, e.SideTexture);
        });
        return new TileCatalog(tiles);
    }

    private sealed record TileCatalogFile(List<TileEntry>? Tiles);

    private sealed record TileEntry(
        string? Code,
        string? Name,
        TileKind Kind,
        string? TopColor,
        string? SideColor,
        string? TopTexture,
        string? SideTexture);
}
