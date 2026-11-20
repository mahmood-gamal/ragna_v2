namespace Game.Core.Camera;

/// <summary>
/// Camera rig state: yaw in 45° steps and a clamped zoom distance.
/// <see cref="TargetYawDegrees"/> is unbounded (it keeps counting past 360°) so the view can ease
/// toward it without spinning the long way round when it wraps; <see cref="YawStep"/> is the wrapped 0–7 index.
/// </summary>
public sealed class CameraRigModel
{
    public const float StepDegrees = 45f;
    public const int StepCount = 8;

    private int _yawSteps;

    public CameraRigModel(CameraSettings settings)
    {
        Settings = settings;
        if (settings.MinDistance > settings.MaxDistance)
            throw new ArgumentException("MinDistance must not exceed MaxDistance.", nameof(settings));
        TargetDistance = Math.Clamp(settings.DefaultDistance, settings.MinDistance, settings.MaxDistance);
    }

    public CameraSettings Settings { get; }

    public int YawStep => ((_yawSteps % StepCount) + StepCount) % StepCount;

    public float TargetYawDegrees => _yawSteps * StepDegrees;

    public float TargetDistance { get; private set; }

    /// <summary>Orbit counter-clockwise (seen from above).</summary>
    public void RotateLeft() => _yawSteps++;

    /// <summary>Orbit clockwise (seen from above).</summary>
    public void RotateRight() => _yawSteps--;

    /// <summary>Positive notches zoom in (closer), negative zoom out.</summary>
    public void Zoom(int notches) =>
        TargetDistance = Math.Clamp(TargetDistance - notches * Settings.ZoomStep, Settings.MinDistance, Settings.MaxDistance);
}
