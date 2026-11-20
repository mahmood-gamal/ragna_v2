using System.Numerics;
using Game.Core.Map;

namespace Game.Core.Tests.Map;

public class MapLayoutTests
{
    private static MapDefinition Map(string rows) =>
        MapParser.Parse(TestData.MapJson(rows), TestData.Tiles);

    [Fact]
    public void Build_StacksBlocksUpToTheSurface()
    {
        var cells = MapLayout.Build(Map("""["g3"]"""));

        Assert.Equal(
        [
            new LayoutCell(0, 0, 0, 'g', CellShape.Block, 0),
            new LayoutCell(0, 1, 0, 'g', CellShape.Block, 0),
            new LayoutCell(0, 2, 0, 'g', CellShape.Block, 0),
        ], cells);
    }

    [Theory]
    [InlineData("n", 0)]
    [InlineData("w", 1)]
    [InlineData("s", 2)]
    [InlineData("e", 3)]
    public void Build_PlacesRampOnTopLevelWithRotation(string dir, int quarterTurns)
    {
        var cells = MapLayout.Build(Map($$"""["g2{{dir}}"]"""));

        Assert.Equal(
        [
            new LayoutCell(0, 0, 0, 'g', CellShape.Block, 0),
            new LayoutCell(0, 1, 0, 'g', CellShape.Ramp, quarterTurns),
        ], cells);
    }

    [Fact]
    public void Build_WaterHasBlocksBelowAndASurfaceOnTop()
    {
        var cells = MapLayout.Build(Map("""["g1 w2"]"""));

        Assert.Equal(
        [
            new LayoutCell(0, 0, 0, 'g', CellShape.Block, 0),
            new LayoutCell(1, 0, 0, 'w', CellShape.WaterBlock, 0),
            new LayoutCell(1, 1, 0, 'w', CellShape.WaterSurface, 0),
        ], cells);
    }

    [Fact]
    public void Build_UsesColumnForXAndRowForZ()
    {
        var cells = MapLayout.Build(Map("""["g1 g1", "g1 r1"]"""));
        Assert.Contains(new LayoutCell(1, 0, 1, 'r', CellShape.Block, 0), cells);
    }

    [Fact]
    public void SurfaceHeight_FlatIsTopOfStack_RampIsMidpoint()
    {
        Assert.Equal(1.5f, MapLayout.SurfaceHeight(new MapCell('g', 3)));
        Assert.Equal(1.25f, MapLayout.SurfaceHeight(new MapCell('g', 3, SlopeDirection.North)));
    }

    [Fact]
    public void CellCenter_IsCenteredOnTheCellSurface()
    {
        var map = Map("""["g1 g1", "g1 g4"]""");
        Assert.Equal(new Vector3(1.5f, 2f, 1.5f), MapLayout.CellCenter(map, new GridPoint(1, 1)));
    }
}
