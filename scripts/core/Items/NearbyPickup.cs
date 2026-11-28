using System.Numerics;

namespace Game.Core.Items;

/// <summary>
/// Chooses what the "pick up nearby" key grabs: the closest item on the ground within a radius,
/// measured on the ground plane (height is ignored, so items on a slope still count).
/// </summary>
public static class NearbyPickup
{
    /// <summary>How far around the player the key looks for items, in world units (cells are 1 unit).</summary>
    public const float DefaultRadius = 3.5f;

    /// <summary>
    /// The index of the closest candidate within <paramref name="radius"/>, or null if there is none.
    /// Ties keep the earlier candidate, so the choice is stable from press to press.
    /// </summary>
    public static int? Closest(Vector3 player, IReadOnlyList<Vector3> candidates, float radius = DefaultRadius)
    {
        int? best = null;
        float bestDistance = radius * radius;
        for (int i = 0; i < candidates.Count; i++)
        {
            float dx = candidates[i].X - player.X, dz = candidates[i].Z - player.Z;
            float d = dx * dx + dz * dz;
            if (d < bestDistance || (d == bestDistance && best is null))
            {
                best = i;
                bestDistance = d;
            }
        }
        return best;
    }
}
