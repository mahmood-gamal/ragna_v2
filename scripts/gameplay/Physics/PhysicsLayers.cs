namespace Game.Gameplay.Physics;

/// <summary>Collision layer bits; names match [layer_names] in project.godot.</summary>
public static class PhysicsLayers
{
    public const uint Terrain = 1u << 0;
    public const uint Water = 1u << 1;
    public const uint Player = 1u << 2;
    public const uint Monsters = 1u << 3;
    public const uint Items = 1u << 4;
    public const uint Npcs = 1u << 5;

    /// <summary>Render layers (VisualInstance3D.Layers). Decals use this to skip actors.</summary>
    public const uint RenderWorld = 1u << 0;
    public const uint RenderActors = 1u << 1;
}
