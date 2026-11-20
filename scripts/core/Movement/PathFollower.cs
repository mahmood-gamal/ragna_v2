using System.Numerics;

namespace Game.Core.Movement;

/// <summary>
/// Follows a list of waypoints using horizontal (XZ) distance only. Baked navmeshes float a little above
/// the ground, by different amounts in different places, so comparing full 3D distance can leave an actor
/// standing on a waypoint it never counts as reached. Height is left to physics (gravity and floor snap).
/// </summary>
public sealed class PathFollower
{
    private readonly List<Vector3> _points = [];
    private int _index;

    /// <param name="arriveRadius">Horizontal distance at which a waypoint counts as reached.</param>
    public PathFollower(float arriveRadius = 0.05f) => ArriveRadius = arriveRadius;

    public float ArriveRadius { get; }

    public bool HasPath => _index < _points.Count;

    public IReadOnlyList<Vector3> Points => _points;

    /// <summary>The waypoint currently steered toward, if any.</summary>
    public Vector3? CurrentWaypoint => HasPath ? _points[_index] : null;

    public void SetPath(IEnumerable<Vector3> points)
    {
        _points.Clear();
        _points.AddRange(points);
        _index = 0;
    }

    public void Clear()
    {
        _points.Clear();
        _index = 0;
    }

    /// <summary>
    /// Advances past reached waypoints and returns the horizontal offset (Y = 0) from
    /// <paramref name="position"/> to the current waypoint, or null when the path is complete.
    /// </summary>
    public Vector3? Steer(Vector3 position)
    {
        while (_index < _points.Count && HorizontalDistance(position, _points[_index]) <= ArriveRadius)
            _index++;

        if (_index >= _points.Count)
            return null;

        var offset = _points[_index] - position;
        return offset with { Y = 0f };
    }

    public static float HorizontalDistance(Vector3 a, Vector3 b) =>
        MathF.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Z - b.Z) * (a.Z - b.Z));
}
