using Game.Core.Map;

namespace Game.Core.Tests.Map;

public class MapParserTests
{
    [Fact]
    public void Parse_ReadsDimensionsCellsAndSpawn()
    {
        var map = MapParser.Parse(
            TestData.MapJson("""["g1 g2n  r3", "w1 g1 g12e"]""", """{"x":1,"z":1}"""), TestData.Tiles);

        Assert.Equal("Test", map.Name);
        Assert.Equal(3, map.Width);
        Assert.Equal(2, map.Depth);
        Assert.Equal(new GridPoint(1, 1), map.Spawn);
        Assert.Equal(new MapCell('g', 1), map.At(0, 0));
        Assert.Equal(new MapCell('g', 2, SlopeDirection.North), map.At(1, 0));
        Assert.Equal(new MapCell('r', 3), map.At(2, 0));
        Assert.Equal(new MapCell('w', 1), map.At(0, 1));
        Assert.Equal(new MapCell('g', 12, SlopeDirection.East), map.At(2, 1));
    }

    [Fact]
    public void Parse_DefaultsSpawnToCenterWhenMissing()
    {
        var map = MapParser.Parse("""{ "rows": ["g1 g1 g1", "g1 g1 g1", "g1 g1 g1"] }""", TestData.Tiles);
        Assert.Equal(new GridPoint(1, 1), map.Spawn);
    }

    [Theory]
    [InlineData("""["g1 g1", "g1"]""")]          // ragged rows
    [InlineData("""["g1 x1"]""")]                // unknown tile
    [InlineData("""["g1 g"]""")]                 // missing height
    [InlineData("""["g1 g0"]""")]                // height below 1
    [InlineData("""["g1 g99"]""")]               // height above max
    [InlineData("""["g1 g2q"]""")]               // bad slope direction
    [InlineData("""["g1 w2n"]""")]               // water slope
    [InlineData("""["g1 G1"]""")]                // uppercase
    [InlineData("""[]""")]                       // no rows
    [InlineData("""[""]""")]                     // empty row
    public void Parse_RejectsMalformedRows(string rows) =>
        Assert.Throws<MapFormatException>(() => MapParser.Parse(TestData.MapJson(rows), TestData.Tiles));

    [Fact]
    public void Parse_RejectsSpawnOutsideMap() =>
        Assert.Throws<MapFormatException>(() =>
            MapParser.Parse(TestData.MapJson("""["g1 g1"]""", """{"x":5,"z":0}"""), TestData.Tiles));

    [Fact]
    public void Parse_RejectsSpawnOnWater() =>
        Assert.Throws<MapFormatException>(() =>
            MapParser.Parse(TestData.MapJson("""["w1 g1"]""", """{"x":0,"z":0}"""), TestData.Tiles));

    [Fact]
    public void Parse_ErrorMessageNamesTheBadCell()
    {
        var ex = Assert.Throws<MapFormatException>(() =>
            MapParser.Parse(TestData.MapJson("""["g1 g1", "g1 ??"]"""), TestData.Tiles));
        Assert.Contains("(1, 1)", ex.Message);
    }
}
