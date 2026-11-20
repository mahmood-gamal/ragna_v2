using System.Numerics;
using Game.Core.Combat;
using Game.Core.Movement;

namespace Game.Core.Ai;

public enum BrainState
{
    Idle,
    Wander,
    Chase,
    Attack,
    Return,
}

/// <param name="Aggressive">Attacks the player on sight; passive monsters only fight back.</param>
/// <param name="AggroRadius">How close the player must be for an aggressive monster to notice.</param>
/// <param name="LeashRadius">How far from its spawn a monster will chase before giving up and walking back.</param>
/// <param name="WanderRadius">Idle wandering stays within this distance of the spawn.</param>
public sealed record MonsterBehavior(
    bool Aggressive = false,
    float AggroRadius = 5f,
    float LeashRadius = 12f,
    float WanderRadius = 4f,
    float IdleMin = 2f,
    float IdleMax = 5f,
    float ChaseRepathInterval = 0.3f);

/// <summary>What the monster senses this tick.</summary>
public readonly record struct BrainInput(
    Vector3 Position,
    Vector3 SpawnPoint,
    Vector3? TargetPosition,
    bool TargetAlive,
    bool IsMoving,
    bool AttackReady,
    float AttackRange,
    float DeltaSeconds);

public enum BrainCommandType
{
    None,
    MoveTo,
    Stop,
    Attack,
}

/// <summary>
/// What the monster should do this tick. <see cref="RestoreHealth"/> is set when a leashing monster gets
/// back to its spawn and resets.
/// </summary>
public readonly record struct BrainCommand(BrainCommandType Type, Vector3 Point = default, bool RestoreHealth = false)
{
    public static BrainCommand None => default;
    public static BrainCommand Stop => new(BrainCommandType.Stop);
    public static BrainCommand Attack => new(BrainCommandType.Attack);
    public static BrainCommand MoveTo(Vector3 p) => new(BrainCommandType.MoveTo, p);
}

/// <summary>
/// Monster AI as a small state machine with no engine dependency:
/// Idle ⇄ Wander around the spawn; Chase/Attack a target once aggroed (on sight if aggressive, or when hit);
/// Return to the spawn when the target dies, escapes, or the monster is dragged past its leash.
/// All distances are horizontal.
/// </summary>
public sealed class MonsterBrain
{
    /// <summary>Extra range before an attacking monster starts chasing again, so it doesn't flicker at the edge.</summary>
    public const float AttackRangeSlack = 0.3f;

    /// <summary>Close enough to the spawn to stop returning.</summary>
    public const float HomeRadius = 0.6f;

    private readonly MonsterBehavior _behavior;
    private readonly IRandomSource _rng;
    private float _idleTimer;
    private float _repathTimer;
    private bool _provoked;

    public MonsterBrain(MonsterBehavior behavior, IRandomSource rng)
    {
        _behavior = behavior;
        _rng = rng;
        _idleTimer = NextIdleTime();
    }

    public BrainState State { get; private set; } = BrainState.Idle;

    /// <summary>Call when the monster is hit: it fights back even if passive.</summary>
    public void Provoke() => _provoked = true;

    /// <summary>Back to a fresh idle state (on respawn).</summary>
    public void Reset()
    {
        State = BrainState.Idle;
        _provoked = false;
        _idleTimer = NextIdleTime();
    }

    public BrainCommand Tick(in BrainInput input)
    {
        bool hasTarget = input.TargetPosition is not null && input.TargetAlive;
        float toTarget = hasTarget ? PathFollower.HorizontalDistance(input.Position, input.TargetPosition!.Value) : float.MaxValue;
        float fromSpawn = PathFollower.HorizontalDistance(input.Position, input.SpawnPoint);

        if (!hasTarget)
            _provoked = false;

        switch (State)
        {
            case BrainState.Idle:
            case BrainState.Wander:
                if (hasTarget && (_provoked || (_behavior.Aggressive && toTarget <= _behavior.AggroRadius)))
                    return EnterChase(input);
                return State == BrainState.Idle ? TickIdle(input) : TickWander(input);

            case BrainState.Chase:
            case BrainState.Attack:
                if (!hasTarget || fromSpawn > _behavior.LeashRadius)
                    return EnterReturn(input);
                return State == BrainState.Chase ? TickChase(input, toTarget) : TickAttack(input, toTarget);

            case BrainState.Return:
                if (fromSpawn <= HomeRadius || !input.IsMoving && fromSpawn <= HomeRadius * 3f)
                {
                    Reset();
                    return new BrainCommand(BrainCommandType.Stop, RestoreHealth: true);
                }
                return input.IsMoving ? BrainCommand.None : BrainCommand.MoveTo(input.SpawnPoint);
        }
        return BrainCommand.None;
    }

    private BrainCommand TickIdle(in BrainInput input)
    {
        _idleTimer -= input.DeltaSeconds;
        if (_idleTimer > 0f)
            return BrainCommand.None;

        float angle = _rng.NextFloat() * MathF.PI * 2f;
        float radius = MathF.Sqrt(_rng.NextFloat()) * _behavior.WanderRadius; // uniform over the disc
        var point = input.SpawnPoint + new Vector3(MathF.Cos(angle) * radius, 0f, MathF.Sin(angle) * radius);
        State = BrainState.Wander;
        return BrainCommand.MoveTo(point);
    }

    private BrainCommand TickWander(in BrainInput input)
    {
        if (input.IsMoving)
            return BrainCommand.None;
        State = BrainState.Idle;
        _idleTimer = NextIdleTime();
        return BrainCommand.None;
    }

    private BrainCommand EnterChase(in BrainInput input)
    {
        State = BrainState.Chase;
        _repathTimer = _behavior.ChaseRepathInterval;
        return BrainCommand.MoveTo(input.TargetPosition!.Value);
    }

    private BrainCommand TickChase(in BrainInput input, float toTarget)
    {
        if (toTarget <= input.AttackRange)
        {
            State = BrainState.Attack;
            return input.AttackReady ? BrainCommand.Attack : BrainCommand.Stop;
        }

        _repathTimer -= input.DeltaSeconds;
        if (_repathTimer > 0f && input.IsMoving)
            return BrainCommand.None;
        _repathTimer = _behavior.ChaseRepathInterval;
        return BrainCommand.MoveTo(input.TargetPosition!.Value);
    }

    private BrainCommand TickAttack(in BrainInput input, float toTarget)
    {
        if (toTarget > input.AttackRange + AttackRangeSlack)
            return EnterChase(input);
        return input.AttackReady ? BrainCommand.Attack : BrainCommand.None;
    }

    private BrainCommand EnterReturn(in BrainInput input)
    {
        State = BrainState.Return;
        _provoked = false;
        return BrainCommand.MoveTo(input.SpawnPoint);
    }

    private float NextIdleTime() =>
        _behavior.IdleMin + _rng.NextFloat() * MathF.Max(0f, _behavior.IdleMax - _behavior.IdleMin);
}
