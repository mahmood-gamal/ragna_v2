using Game.Core;
using Game.Core.Camera;
using Godot;

namespace Game.Gameplay.Camera;

/// <summary>
/// Orbit camera: follows a target, fixed pitch, Q/E rotate in 45° steps, wheel zooms.
/// Builds its own pivot nodes: rig (follows) → yaw → pitch → Camera3D (pulled back by the zoom distance).
/// Uses a narrow-FOV perspective camera for a near-isometric look that still has some depth.
/// </summary>
public partial class CameraRig : Node3D
{
    [Export] public Node3D? Target { get; set; }

    /// <summary>Aim slightly above the target's feet so the character sits near screen center.</summary>
    [Export] public float TargetHeightOffset { get; set; } = 0.8f;

    private CameraRigModel _model = new(new CameraSettings());
    private Node3D _yaw = null!;
    private Node3D _pitch = null!;
    private Camera3D _camera = null!;
    private float _yawDegrees;
    private float _distance;

    public Camera3D Camera => _camera;

    public override void _Ready()
    {
        _yaw = new Node3D { Name = "Yaw" };
        _pitch = new Node3D { Name = "Pitch" };
        _camera = new Camera3D { Name = "Camera" };
        AddChild(_yaw);
        _yaw.AddChild(_pitch);
        _pitch.AddChild(_camera);
        _camera.MakeCurrent();
        Configure(_model.Settings);
    }

    public void Configure(CameraSettings settings)
    {
        _model = new CameraRigModel(settings);
        _camera.Fov = settings.FovDegrees;
        _camera.Near = 0.5f;
        _camera.Far = 200f;
        _pitch.RotationDegrees = new Vector3(-settings.PitchDegrees, 0f, 0f);
        SnapToTarget();
    }

    /// <summary>Jumps straight to the target state, e.g. after spawning.</summary>
    public void SnapToTarget()
    {
        _yawDegrees = _model.TargetYawDegrees;
        _distance = _model.TargetDistance;
        if (Target is not null)
            GlobalPosition = FollowPoint();
        Apply();
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event.IsActionPressed("cam_rotate_left")) _model.RotateLeft();
        else if (@event.IsActionPressed("cam_rotate_right")) _model.RotateRight();
        else if (@event.IsActionPressed("cam_zoom_in")) _model.Zoom(1);
        else if (@event.IsActionPressed("cam_zoom_out")) _model.Zoom(-1);
        else return;
        GetViewport().SetInputAsHandled();
    }

    public override void _Process(double delta)
    {
        float dt = (float)delta;
        var s = _model.Settings;

        if (Target is not null)
        {
            var goal = FollowPoint();
            var p = GlobalPosition;
            GlobalPosition = new Vector3(
                Smoothing.ExpDecay(p.X, goal.X, s.FollowSharpness, dt),
                Smoothing.ExpDecay(p.Y, goal.Y, s.FollowSharpness, dt),
                Smoothing.ExpDecay(p.Z, goal.Z, s.FollowSharpness, dt));
        }

        _yawDegrees = Smoothing.ExpDecay(_yawDegrees, _model.TargetYawDegrees, s.RotateSharpness, dt);
        _distance = Smoothing.ExpDecay(_distance, _model.TargetDistance, s.ZoomSharpness, dt);
        Apply();
    }

    private Vector3 FollowPoint() => Target!.GlobalPosition + Vector3.Up * TargetHeightOffset;

    private void Apply()
    {
        _yaw.RotationDegrees = new Vector3(0f, _yawDegrees, 0f);
        _camera.Position = new Vector3(0f, 0f, _distance);
    }
}
