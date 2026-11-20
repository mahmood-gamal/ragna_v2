namespace Game.Core;

public static class Smoothing
{
    /// <summary>
    /// Frame-rate independent exponential approach toward <paramref name="target"/>.
    /// Higher sharpness converges faster; a non-positive sharpness snaps immediately.
    /// </summary>
    public static float ExpDecay(float current, float target, float sharpness, float deltaSeconds)
    {
        if (sharpness <= 0f)
            return target;
        float t = 1f - MathF.Exp(-sharpness * deltaSeconds);
        return current + (target - current) * t;
    }
}
