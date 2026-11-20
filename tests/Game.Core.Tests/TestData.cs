using Game.Core.Map;

namespace Game.Core.Tests;

internal static class TestData
{
    public static TileCatalog Tiles { get; } = new(
    [
        new TileDefinition('g', "grass", TileKind.Ground, "#00ff00", "#885500"),
        new TileDefinition('r', "rock", TileKind.Ground, "#888888", "#666666"),
        new TileDefinition('w', "water", TileKind.Water, "#0000ff", "#0000aa"),
    ]);

    public static string MapJson(string rowsJson, string spawn = """{"x":0,"z":0}""") =>
        $$"""{ "name": "Test", "spawn": {{spawn}}, "rows": {{rowsJson}} }""";
}
