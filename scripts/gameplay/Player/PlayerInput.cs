using Game.Core.Movement;
using Game.Gameplay.Movement;
using Game.Gameplay.Physics;
using Game.Gameplay.Util;
using Godot;

namespace Game.Gameplay.Player;

/// <summary>
/// Click-to-move. A press starts in <see cref="_UnhandledInput"/> so UI controls can consume clicks first;
/// while held, the cursor is re-sampled each physics frame and <see cref="HoldToMoveTracker"/> throttles repaths.
/// </summary>
public partial class PlayerInput : Node
{
    public const string MoveAction = "move_click";
    private const float RayLength = 500f;

    [Signal] public delegate void DestinationIssuedEventHandler(Vector3 destination);

    private NavMover _mover = null!;
    private HoldToMoveTracker _tracker = new(new MovementSettings());
    private bool _held;

    /// <summary>Input is ignored until the navmesh is ready.</summary>
    public bool InputEnabled { get; set; }

    public override void _Ready() => _mover = GetParent().GetNode<NavMover>("NavMover");

    public void Configure(MovementSettings settings) => _tracker = new HoldToMoveTracker(settings);

    public override void _UnhandledInput(InputEvent @event)
    {
        if (InputEnabled && @event.IsActionPressed(MoveAction))
        {
            _held = true;
            GetViewport().SetInputAsHandled();
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        // Releases are read from Input rather than events so a release over a UI control still ends the hold.
        if (!Input.IsActionPressed(MoveAction))
            _held = false;

        bool down = InputEnabled && _held;
        Vector3? cursor = down ? CursorOnNavMesh() : null;

        var destination = _tracker.Update(down, cursor?.ToNumerics(), (float)delta);
        if (destination is { } d)
        {
            var target = d.ToGodot();
            _mover.MoveTo(target);
            EmitSignal(SignalName.DestinationIssued, target);
        }
    }

    /// <summary>Raycasts the mouse onto terrain or water, then snaps to the nearest navmesh point (e.g. the shore).</summary>
    private Vector3? CursorOnNavMesh()
    {
        var camera = GetViewport().GetCamera3D();
        if (camera is null)
            return null;

        var mouse = GetViewport().GetMousePosition();
        var from = camera.ProjectRayOrigin(mouse);
        var to = from + camera.ProjectRayNormal(mouse) * RayLength;
        var query = PhysicsRayQueryParameters3D.Create(from, to, PhysicsLayers.Terrain | PhysicsLayers.Water);

        var world = camera.GetWorld3D();
        var hit = world.DirectSpaceState.IntersectRay(query);
        if (hit.Count == 0)
            return null;

        var point = hit["position"].AsVector3();
        return NavigationServer3D.MapGetClosestPoint(world.NavigationMap, point);
    }
}
