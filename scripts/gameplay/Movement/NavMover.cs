using Game.Core.Movement;
using Game.Gameplay.Util;
using Godot;

namespace Game.Gameplay.Movement;

/// <summary>
/// Drives its parent CharacterBody3D along a navmesh path. Reusable by the player now and monsters later.
/// Paths come straight from NavigationServer3D and are followed by <see cref="PathFollower"/> on XZ only;
/// NavigationAgent3D isn't used because its 3D waypoint check stalls where the baked mesh floats above the ground.
/// </summary>
public partial class NavMover : Node
{
    [Signal] public delegate void ArrivedEventHandler();

    [Export] public float MoveSpeed { get; set; } = 4.5f;

    /// <summary>Optional visual turned to face the direction of travel (the placeholder body; M2 uses facing for sprites).</summary>
    [Export] public Node3D? FacingVisual { get; set; }

    private readonly PathFollower _follower = new();
    private CharacterBody3D _body = null!;

    /// <summary>Last horizontal direction of travel (unit length). Points north (-Z) before the first move.</summary>
    public Vector3 Facing { get; private set; } = Vector3.Forward;

    public bool IsMoving => _follower.HasPath;

    public override void _Ready() => _body = GetParent<CharacterBody3D>();

    /// <summary>Paths to <paramref name="destination"/>. Returns false if no path exists.</summary>
    public bool MoveTo(Vector3 destination)
    {
        var map = _body.GetWorld3D().NavigationMap;
        var path = NavigationServer3D.MapGetPath(map, _body.GlobalPosition, destination, optimize: true);
        if (path.Length == 0)
        {
            _follower.Clear();
            return false;
        }
        _follower.SetPath(path.Select(p => p.ToNumerics()));
        return true;
    }

    public void Stop() => _follower.Clear();

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        var velocity = _body.Velocity;
        bool wasMoving = _follower.HasPath;

        var offset = _follower.Steer(_body.GlobalPosition.ToNumerics())?.ToGodot();
        if (offset is { } o && o.LengthSquared() > 0f)
        {
            float distance = o.Length();
            var dir = o / distance;
            // Never overshoot the waypoint in one step, so arrival is exact and there's no jitter.
            float speed = dt > 0f ? Mathf.Min(MoveSpeed, distance / dt) : MoveSpeed;
            Facing = dir;
            velocity.X = dir.X * speed;
            velocity.Z = dir.Z * speed;
        }
        else
        {
            velocity.X = 0f;
            velocity.Z = 0f;
        }

        velocity.Y = _body.IsOnFloor() ? 0f : velocity.Y + _body.GetGravity().Y * dt;
        _body.Velocity = velocity;
        _body.MoveAndSlide();

        if (wasMoving && !_follower.HasPath)
            EmitSignal(SignalName.Arrived);

        if (FacingVisual is not null)
            FacingVisual.Rotation = new Vector3(0f, Mathf.Atan2(-Facing.X, -Facing.Z), 0f);
    }
}
