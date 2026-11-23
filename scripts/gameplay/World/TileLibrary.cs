using Game.Core.Map;
using Godot;

namespace Game.Gameplay.World;

/// <summary>
/// Builds a MeshLibrary in code from the tile set: one item per (tile, shape) pair.
/// Doing this at runtime means tiles stay data-driven and no editor step is needed to make the library.
/// </summary>
public sealed class TileLibrary : IDisposable
{
    private readonly Dictionary<(char Tile, CellShape Shape), int> _itemIds;

    private TileLibrary(MeshLibrary library, Dictionary<(char, CellShape), int> itemIds)
    {
        Library = library;
        _itemIds = itemIds;
    }

    public MeshLibrary Library { get; }

    public int ItemId(char tile, CellShape shape) =>
        _itemIds.TryGetValue((tile, shape), out int id)
            ? id
            : throw new KeyNotFoundException($"No mesh library item for tile '{tile}' shape {shape}.");

    /// <summary>
    /// Releases the C# wrapper once GridMaps hold the library, so Godot frees it with them at exit
    /// rather than waiting on the garbage collector (which shows up as leaked shape RIDs).
    /// </summary>
    public void Dispose() => Library.Dispose();

    public static TileLibrary Build(TileCatalog tiles)
    {
        var library = new MeshLibrary();
        var ids = new Dictionary<(char, CellShape), int>();
        int nextId = 0;

        void Add(TileDefinition tile, CellShape shape, Mesh mesh, Shape3D collision)
        {
            int id = nextId++;
            library.CreateItem(id);
            library.SetItemName(id, $"{tile.Name}_{shape}");
            library.SetItemMesh(id, mesh);
            using (var shapes = new Godot.Collections.Array { collision, Transform3D.Identity })
                library.SetItemShapes(id, shapes);
            ids[(tile.Code, shape)] = id;

            // The library now holds its own references. Releasing the C# wrappers right away lets Godot free
            // these resources with the library, instead of reporting them as leaked if the GC hasn't run by exit.
            mesh.Dispose();
            collision.Dispose();
        }

        foreach (var tile in tiles.All.OrderBy(t => t.Code))
        {
            if (tile.Kind == TileKind.Water)
            {
                var water = WaterMaterial(tile);
                Add(tile, CellShape.WaterBlock, TileMeshFactory.WaterBlock(water), TileMeshFactory.BlockShape());
                Add(tile, CellShape.WaterSurface, TileMeshFactory.WaterSurface(water), TileMeshFactory.BlockShape());
            }
            else
            {
                var top = GroundMaterial(tile.TopColor, tile.TopTexture, seed: tile.Code * 31);
                var sides = GroundMaterial(tile.SideColor, tile.SideTexture, seed: tile.Code * 31 + 7);
                Add(tile, CellShape.Block, TileMeshFactory.Block(top, sides), TileMeshFactory.BlockShape());
                Add(tile, CellShape.Ramp, TileMeshFactory.Ramp(top, sides), TileMeshFactory.RampShape());
                Add(tile, CellShape.Fill, TileMeshFactory.Fill(sides), TileMeshFactory.BlockShape());
            }
        }

        return new TileLibrary(library, ids);
    }

    private static StandardMaterial3D GroundMaterial(string color, string? texturePath, int seed)
    {
        var baseColor = Color.FromHtml(color);
        Texture2D texture = texturePath is not null && ResourceLoader.Exists(texturePath)
            ? GD.Load<Texture2D>(texturePath)
            : PlaceholderTextures.Tile(baseColor, seed);

        return new StandardMaterial3D
        {
            AlbedoTexture = texture,
            // Nearest filtering keeps texels crisp for the pixel-art look.
            TextureFilter = BaseMaterial3D.TextureFilterEnum.NearestWithMipmaps,
            Roughness = 1f,
        };
    }

    private static StandardMaterial3D WaterMaterial(TileDefinition tile)
    {
        var color = Color.FromHtml(tile.TopColor);
        color.A = 0.75f;
        return new StandardMaterial3D
        {
            AlbedoColor = color,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            Roughness = 0.15f,
            Metallic = 0.1f,
        };
    }
}
