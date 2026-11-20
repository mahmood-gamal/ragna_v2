using Game.Core.Movement;
using Game.Gameplay.Actors;
using Game.Gameplay.Physics;
using Game.Gameplay.Util;
using Godot;

namespace Game.Gameplay.Player;

/// <summary>
/// Mouse controls. A press starts in <see cref="_UnhandledInput"/> (so UI can consume clicks first) and is
/// resolved in the next physics frame, where raycasts are safe:
/// clicking a monster engages it (auto-attack); clicking ground moves, and holding keeps steering toward
/// the cursor with repaths throttled by <see cref="HoldToMoveTracker"/>.
/// </summary>
public partial class PlayerInput : Node
{
    public const string MoveAction = "move_click";
    private const float RayLength = 500f;

    [Signal] public delegate void DestinationIssuedEventHandler(Vector3 destination);

    private PlayerCharacter _player = null!;
    private HoldToMoveTracker _tracker = new(new MovementSettings());
    private bool _pressPending;
    private bool _held;

    /// <summary>Input is ignored until the world is ready.</summary>
    public bool InputEnabled { get; set; }

    public override void _Ready() => _player = GetParent<PlayerCharacter>();

    public void Configure(MovementSettings settings) => _tracker = new HoldToMoveTracker(settings);

    public override void _UnhandledInput(InputEvent @event)
    {
        if (InputEnabled && @event.IsActionPressed(MoveAction))
        {
            _pressPending = true;
            GetViewport().SetInputAsHandled();
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        // Releases are read from Input rather than events so a release over a UI control still ends the hold.
        if (!Input.IsActionPressed(MoveAction))
            _held = false;

        bool canAct = InputEnabled && !_player.IsDead;
        if (_pressPending)
        {
            _pressPending = false;
            if (canAct)
                ResolvePress();
        }

        bool down = canAct && _held;
        Vector3? cursor = down ? PickGround() : null;
        if (_tracker.Update(down, cursor?.ToNumerics(), (float)delta) is { } d)
        {
            var target = d.ToGodot();
            _player.Disengage();
            if (_player.Mover.MoveTo(target))
                EmitSignal(SignalName.DestinationIssued, target);
        }
    }

    private void ResolvePress()
    {
        if (Raycast(PhysicsLayers.Monsters) is { Collider: Monster monster } && !monster.IsDead)
        {
            _player.Engage(monster);
            _held = false;
            return;
        }
        _held = true; // the hold tracker issues the first move this same frame
    }

    /// <summary>Mouse ray onto terrain or water, snapped to the nearest navmesh point (e.g. the shore).</summary>
    private Vector3? PickGround()
    {
        if (Raycast(PhysicsLayers.Terrain | PhysicsLayers.Water) is not { } hit)
            return null;
        return NavigationServer3D.MapGetClosestPoint(_player.GetWorld3D().NavigationMap, hit.Position);
    }

    private readonly record struct Hit(Vector3 Position, GodotObject? Collider);

    private Hit? Raycast(uint mask)
    {
        var camera = GetViewport().GetCamera3D();
        if (camera is null)
            return null;

        var mouse = GetViewport().GetMousePosition();
        var from = camera.ProjectRayOrigin(mouse);
        var to = from + camera.ProjectRayNormal(mouse) * RayLength;
        var query = PhysicsRayQueryParameters3D.Create(from, to, mask);
        var result = camera.GetWorld3D().DirectSpaceState.IntersectRay(query);
        if (result.Count == 0)
            return null;
        return new Hit(result["position"].AsVector3(), result["collider"].AsGodotObject());
    }
}
