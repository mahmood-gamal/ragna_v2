using Game.Core.Items;
using Game.Core.Movement;
using Game.Gameplay.Actors;
using Game.Gameplay.Items;
using Game.Gameplay.Physics;
using Game.Gameplay.Util;
using Godot;

namespace Game.Gameplay.Player;

/// <summary>
/// Mouse controls. A press starts in <see cref="_UnhandledInput"/> (so UI can consume clicks first) and is
/// resolved in the next physics frame, where raycasts are safe:
/// clicking a monster engages it (auto-attack), clicking an item picks it up, clicking an NPC talks to it,
/// clicking ground moves, and
/// holding keeps steering toward the cursor with repaths throttled by <see cref="HoldToMoveTracker"/>.
/// Whatever is under the cursor gets highlighted.
/// </summary>
public partial class PlayerInput : Node
{
    public const string MoveAction = "move_click";
    public const string PickupNearbyAction = "pickup_nearby";
    private const float RayLength = 500f;

    [Signal] public delegate void DestinationIssuedEventHandler(Vector3 destination);

    private PlayerCharacter _player = null!;
    private HoldToMoveTracker _tracker = new(new MovementSettings());
    private IHoverable? _hovered;
    private bool _pressPending;
    private bool _pickupPending;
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
        else if (InputEnabled && @event.IsActionPressed(PickupNearbyAction, allowEcho: false))
        {
            _pickupPending = true;
            GetViewport().SetInputAsHandled();
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        // Releases are read from Input rather than events so a release over a UI control still ends the hold.
        if (!Input.IsActionPressed(MoveAction))
            _held = false;

        bool canAct = InputEnabled && !_player.IsDead;
        var pick = canAct && !_held ? PickInteractable() : null;
        SetHovered(pick as IHoverable);

        if (_pressPending)
        {
            _pressPending = false;
            if (canAct)
                ResolvePress(pick);
        }

        if (_pickupPending)
        {
            _pickupPending = false;
            if (canAct)
                PickUpNearby();
        }

        bool down = canAct && _held;
        Vector3? cursor = down ? PickGround() : null;
        if (_tracker.Update(down, cursor?.ToNumerics(), (float)delta) is { } d)
        {
            var target = d.ToGodot();
            _player.ClearOrders();
            if (_player.Mover.MoveTo(target))
                EmitSignal(SignalName.DestinationIssued, target);
        }
    }

    public override void _ExitTree() => SetHovered(null);

    private void ResolvePress(GodotObject? pick)
    {
        switch (pick)
        {
            case Monster { IsDead: false } monster:
                _player.Engage(monster);
                _held = false;
                return;
            case GroundItem item:
                _player.PickUp(item);
                _held = false;
                return;
            case Npc npc:
                _player.TalkTo(npc);
                _held = false;
                return;
            default:
                _held = true; // the hold tracker issues the first move this same frame
                return;
        }
    }

    /// <summary>
    /// One press = one item: walk to the closest drop within <see cref="NearbyPickup.DefaultRadius"/> and take it.
    /// Pressing again while walking keeps the same target unless a closer one exists.
    /// </summary>
    private void PickUpNearby()
    {
        var items = GetTree().GetNodesInGroup(GroundItem.Group)
            .OfType<GroundItem>()
            .Where(i => IsInstanceValid(i) && !i.IsQueuedForDeletion())
            .ToList();
        var positions = items.Select(i => i.GlobalPosition.ToNumerics()).ToList();
        if (NearbyPickup.Closest(_player.GlobalPosition.ToNumerics(), positions) is not { } index)
        {
            _player.Say("There's nothing nearby to pick up.");
            return;
        }
        _held = false;
        _player.PickUp(items[index]);
    }

    private void SetHovered(IHoverable? hoverable)
    {
        if (ReferenceEquals(hoverable, _hovered))
            return;
        if (_hovered is GodotObject old && IsInstanceValid(old))
            _hovered.SetHovered(false);
        _hovered = hoverable;
        _hovered?.SetHovered(true);
    }

    /// <summary>The monster, NPC or ground item under the cursor, if any.</summary>
    private GodotObject? PickInteractable() =>
        Raycast(PhysicsLayers.Monsters | PhysicsLayers.Items | PhysicsLayers.Npcs, areas: true)?.Collider;

    /// <summary>Mouse ray onto terrain or water, snapped to the nearest navmesh point (e.g. the shore).</summary>
    private Vector3? PickGround()
    {
        if (Raycast(PhysicsLayers.Terrain | PhysicsLayers.Water, areas: false) is not { } hit)
            return null;
        return NavigationServer3D.MapGetClosestPoint(_player.GetWorld3D().NavigationMap, hit.Position);
    }

    private readonly record struct Hit(Vector3 Position, GodotObject? Collider);

    private Hit? Raycast(uint mask, bool areas)
    {
        var viewport = GetViewport();
        var camera = viewport.GetCamera3D();
        if (camera is null)
            return null;

        var mouse = viewport.GetMousePosition();
        var from = camera.ProjectRayOrigin(mouse);
        var to = from + camera.ProjectRayNormal(mouse) * RayLength;
        var query = PhysicsRayQueryParameters3D.Create(from, to, mask);
        query.CollideWithAreas = areas;
        var result = camera.GetWorld3D().DirectSpaceState.IntersectRay(query);
        if (result.Count == 0)
            return null;
        return new Hit(result["position"].AsVector3(), result["collider"].AsGodotObject());
    }
}
