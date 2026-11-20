namespace Game.Core.Map;

public enum TileKind
{
    Ground,
    Water,
}

/// <summary>
/// One tile type in the tile set. Colors are HTML hex strings ("#rrggbb"); textures are optional
/// res:// paths that, when present, replace the generated placeholder texture.
/// </summary>
public sealed record TileDefinition(
    char Code,
    string Name,
    TileKind Kind,
    string TopColor,
    string SideColor,
    string? TopTexture = null,
    string? SideTexture = null);
