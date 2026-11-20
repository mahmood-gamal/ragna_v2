using Game.Core.Map;

namespace Game.Core.Tests.Map;

public class TileCatalogTests
{
    [Fact]
    public void Parse_ReadsTilesWithKindAndColors()
    {
        var set = TileCatalog.Parse("""
            { "tiles": [
              { "code": "g", "name": "grass", "kind": "ground", "topColor": "#112233", "sideColor": "#445566" },
              { "code": "w", "name": "water", "kind": "water", "topColor": "#0000ff", "topTexture": "res://x.png" }
            ] }
            """);

        Assert.Equal(2, set.All.Count);
        Assert.Equal(new TileDefinition('g', "grass", TileKind.Ground, "#112233", "#445566"), set['g']);
        Assert.Equal(TileKind.Water, set['w'].Kind);
        Assert.Equal("#0000ff", set['w'].SideColor); // side falls back to top
        Assert.Equal("res://x.png", set['w'].TopTexture);
    }

    [Theory]
    [InlineData("""{ "tiles": [] }""")]
    [InlineData("""{ "tiles": [ { "code": "G", "kind": "ground" } ] }""")]
    [InlineData("""{ "tiles": [ { "code": "gg", "kind": "ground" } ] }""")]
    [InlineData("""{ "tiles": [ { "code": "g", "kind": "ground" }, { "code": "g", "kind": "ground" } ] }""")]
    [InlineData("not json")]
    public void Parse_RejectsInvalidTileSets(string json) =>
        Assert.Throws<MapFormatException>(() => TileCatalog.Parse(json));

    [Fact]
    public void TryGet_ReturnsFalseForUnknownCode() => Assert.False(TestData.Tiles.TryGet('z', out _));
}
