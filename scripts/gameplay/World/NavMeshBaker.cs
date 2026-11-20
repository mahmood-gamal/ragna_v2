using Game.Gameplay.Physics;
using Godot;

namespace Game.Gameplay.World;

/// <summary>
/// Bakes the navmesh at runtime from the terrain GridMap's collision shapes.
/// The map is generated from data, so baking in the editor isn't possible; a 40×40 map bakes in well under a second.
/// </summary>
public static class NavMeshBaker
{
    /// <summary>Agent radius. Ramps must be at least 2 cells wide, since the mesh is shrunk by this on every edge.</summary>
    public const float AgentRadius = 0.25f;

    public static NavigationMesh CreateNavigationMesh() => new()
    {
        GeometryParsedGeometryType = NavigationMesh.ParsedGeometryType.StaticColliders,
        GeometryCollisionMask = PhysicsLayers.Terrain,
        // The baked surface floats about two cell heights above the ground, so a fine cell height (0.1) keeps
        // it close. Must match navigation/3d/default_cell_height in project.godot; cell size matches the 0.25 default.
        CellSize = 0.25f,
        CellHeight = 0.1f,
        AgentRadius = AgentRadius,
        AgentHeight = 1.5f,
        // A one-level step (0.5) is a cliff. Max climb is kept small so paths also never cut onto a ramp
        // across its side edge, only through its low and high ends.
        AgentMaxClimb = 0.1f,
        AgentMaxSlope = 40f,
    };
}
