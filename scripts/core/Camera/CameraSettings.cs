namespace Game.Core.Camera;

/// <summary>Tuning for the orbit camera. Sharpness values feed <see cref="Smoothing.ExpDecay"/>.</summary>
public sealed record CameraSettings(
    float PitchDegrees = 45f,
    float FovDegrees = 30f,
    float MinDistance = 8f,
    float MaxDistance = 26f,
    float DefaultDistance = 16f,
    float ZoomStep = 2f,
    float FollowSharpness = 12f,
    float RotateSharpness = 10f,
    float ZoomSharpness = 10f);
