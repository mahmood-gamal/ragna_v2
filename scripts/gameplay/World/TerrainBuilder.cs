using Game.Core.Map;
using Game.Gameplay.Physics;
using Godot;

namespace Game.Gameplay.World;

/// <summary>Fills the terrain and water GridMaps from a map layout.</summary>
public static class TerrainBuilder
{
    /// <summary>
    /// Ground and water live in separate GridMaps because a GridMap has one collision layer for all its cells.
    /// Water gets its own layer so clicks can hit it while the navmesh bake (terrain layer only) skips it.
    /// </summary>
    public static void Populate(GridMap terrain, GridMap water, TileLibrary library, IReadOnlyList<LayoutCell> cells)
    {
        Configure(terrain, library, PhysicsLayers.Terrain);
        Configure(water, library, PhysicsLayers.Water);
        terrain.Clear();
        water.Clear();

        foreach (var cell in cells)
        {
            var target = cell.Shape is CellShape.WaterBlock or CellShape.WaterSurface ? water : terrain;
            var basis = new Basis(Vector3.Up, cell.QuarterTurns * Mathf.Pi / 2f);
            target.SetCellItem(
                new Vector3I(cell.X, cell.Y, cell.Z),
                library.ItemId(cell.TileCode, cell.Shape),
                target.GetOrthogonalIndexFromBasis(basis));
        }
    }

    private static void Configure(GridMap grid, TileLibrary library, uint collisionLayer)
    {
        grid.MeshLibrary = library.Library;
        grid.CellSize = new Vector3(MapLayout.CellSize, MapLayout.LevelHeight, MapLayout.CellSize);
        grid.CellCenterX = true;
        grid.CellCenterY = true;
        grid.CellCenterZ = true;
        grid.CollisionLayer = collisionLayer;
        grid.CollisionMask = 0;
    }
}
