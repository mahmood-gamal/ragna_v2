namespace Game.Core.Combat;

/// <summary>Gates basic attacks by the attacker's attack delay.</summary>
public sealed class AttackCooldown
{
    public float Remaining { get; private set; }

    public bool Ready => Remaining <= 0f;

    public void Tick(float deltaSeconds) => Remaining = MathF.Max(0f, Remaining - deltaSeconds);

    public void Start(float delaySeconds) => Remaining = delaySeconds;

    public void Reset() => Remaining = 0f;
}

public enum EngageAction
{
    /// <summary>Out of range: keep moving toward the target.</summary>
    Approach,
    /// <summary>In range and ready: swing now.</summary>
    Attack,
    /// <summary>In range but still on cooldown: stand and face the target.</summary>
    Hold,
}

public static class Engagement
{
    public static EngageAction Decide(float distance, float range, bool attackReady) =>
        distance > range ? EngageAction.Approach : attackReady ? EngageAction.Attack : EngageAction.Hold;
}
