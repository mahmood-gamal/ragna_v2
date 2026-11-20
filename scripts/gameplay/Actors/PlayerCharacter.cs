using Game.Core.Actors;
using Game.Core.Combat;
using Game.Core.Stats;
using Godot;

namespace Game.Gameplay.Actors;

/// <summary>
/// The player: stats, progression and RO-style auto-attack. <see cref="Engage"/> a monster and the player
/// walks into range and keeps attacking until it dies or a new order is given.
/// </summary>
public partial class PlayerCharacter : Actor
{
    /// <summary>How often to re-path toward a moving target.</summary>
    private const float ChaseRepathInterval = 0.25f;

    /// <summary>Seconds before a dead player gets back up at the spawn point.</summary>
    [Export] public float ReviveDelay { get; set; } = 3f;

    private IRandomSource _rng = null!;
    private Monster? _target;
    private float _repathTimer;
    private float _reviveTimer;

    public PlayerDefinition Definition { get; private set; } = null!;
    public Progression Progression { get; private set; } = null!;
    public Vector3 RespawnPoint { get; set; }
    public Monster? Target => _target;
    public override string DisplayName => Definition?.Name ?? Name;
    protected override Vector3 SafePosition => RespawnPoint;

    /// <summary>Human-readable events for the message log (wired up in M4).</summary>
    public event Action<string>? Message;

    public void Configure(PlayerDefinition definition, ExpCurve curve, IRandomSource rng)
    {
        Definition = definition;
        _rng = rng;
        AttackRange = definition.AttackRange;
        Progression = new Progression(curve, definition.Level, 0, definition.StatPoints);
        Progression.LeveledUp += OnLeveledUp;
        InitCombat(new StatSheet(Progression.Level, definition.BaseStats, definition.BaseAttackDelay));
        Died += _ => OnDied();
        MeasureSprite();
    }

    public void Engage(Monster monster)
    {
        if (IsDead || monster.IsDead)
            return;
        _target = monster;
        _repathTimer = 0f;
    }

    public void Disengage() => _target = null;

    public void GrantExp(int amount)
    {
        if (amount <= 0 || IsDead)
            return;
        Progression.AddExp(amount);
        Message?.Invoke($"Gained {amount} base EXP.");
    }

    public bool TryRaiseStat(BaseStat stat)
    {
        if (Progression.TryRaise(Combatant.Stats.Base, stat) is not { } raised)
            return false;
        Combatant.Stats.SetBase(raised);
        return true;
    }

    public override void _PhysicsProcess(double delta)
    {
        base._PhysicsProcess(delta);
        float dt = (float)delta;

        if (IsDead)
        {
            _reviveTimer -= dt;
            if (_reviveTimer <= 0f)
                Revive();
            return;
        }

        Combatant.TickRegen(dt);
        if (_target is null)
            return;
        if (!IsInstanceValid(_target) || _target.IsDead)
        {
            _target = null;
            return;
        }

        float distance = HorizontalDistanceTo(_target);
        switch (Engagement.Decide(distance, AttackRange, AttackReady))
        {
            case EngageAction.Approach:
                _repathTimer -= dt;
                if (_repathTimer <= 0f || !Mover.IsMoving)
                {
                    _repathTimer = ChaseRepathInterval;
                    Mover.MoveTo(_target.GlobalPosition);
                }
                break;
            case EngageAction.Attack:
                TryAttack(_target, _rng);
                break;
            case EngageAction.Hold:
                Mover.Stop();
                Animation.FaceToward(_target.GlobalPosition);
                break;
        }
    }

    private void OnLeveledUp(LevelUpResult result)
    {
        Combatant.Stats.SetLevel(Progression.Level);
        Combatant.RestoreFull();
        Message?.Invoke($"Base level up! Now level {Progression.Level} (+{result.StatPointsGained} stat points).");
    }

    private void OnDied()
    {
        _target = null;
        Mover.Stop();
        _reviveTimer = ReviveDelay;
        Sprite.Modulate = new Color(0.5f, 0.5f, 0.55f);
        Message?.Invoke("You have been defeated…");
    }

    private void Revive()
    {
        GlobalPosition = RespawnPoint;
        Velocity = Vector3.Zero;
        Sprite.Modulate = Colors.White;
        Combatant.RestoreFull();
        Message?.Invoke("You wake up at the field entrance.");
    }
}
