using Godot;

namespace Game.Gameplay.Util;

/// <summary>Converts between core (System.Numerics) and Godot vectors.</summary>
public static class VectorExtensions
{
    public static Vector3 ToGodot(this System.Numerics.Vector3 v) => new(v.X, v.Y, v.Z);

    public static System.Numerics.Vector3 ToNumerics(this Vector3 v) => new(v.X, v.Y, v.Z);
}
