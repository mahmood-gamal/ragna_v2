using Game.Core.Combat;
using Game.Core.Stats;
using Game.Gameplay.Fx;
using Game.Gameplay.Movement;
using Game.Gameplay.Sprites;
using Godot;

namespace Game.Gameplay.Actors;

/// <summary>
/// Shared body for anything that fights: wires a core <see cref="Combatant"/> to the mover, sprite,
/// HP bar and damage numbers, and performs basic attacks. Rules live in Game.Core; this only adapts them.
/// Expects children named NavMover, Sprite, Animation and (optionally) HpBar.
/// </summary>
public partial class Actor : CharacterBody3D
{
    private readonly AttackCooldown _cooldown = new();

    public Combatant Combatant { get; private set; } = null!;
    public NavMover Mover { get; private set; } = null!;
    public DirectionalSprite Sprite { get; private set; } = null!;
    public ActorAnimation Animation { get; private set; } = null!;
    public HpBar3D? HpBar { get; private set; }

    public float AttackRange { get; protected set; } = 1.5f;
    public bool IsDead => Combatant?.IsDead ?? true;
    public virtual string DisplayName => Name;

    /// <summary>Raised once when HP reaches zero.</summary>
    public event Action<Actor>? Died;

    /// <summary>Raised after this actor takes a hit (landed or missed), with the attacker.</summary>
    public event Action<Actor, AttackResult>? Hurt;

    /// <summary>Height of the top of the sprite above the feet, for placing bars and numbers.</summary>
    public float VisualHeight { get; protected set; } = 1.5f;

    public override void _Ready()
    {
        Mover = GetNode<NavMover>("NavMover");
        Sprite = GetNode<DirectionalSprite>("Sprite");
        Animation = GetNode<ActorAnimation>("Animation");
        HpBar = GetNodeOrNull<HpBar3D>("HpBar");
    }

    protected void InitCombat(StatSheet stats)
    {
        if (Combatant is not null)
            Combatant.VitalsChanged -= UpdateHpBar;
        Combatant = new Combatant(stats);
        Combatant.VitalsChanged += UpdateHpBar;
        Combatant.Died += () => Died?.Invoke(this);
        UpdateHpBar();
    }

    /// <summary>Uses the sprite sheet to size where the HP bar and damage numbers go.</summary>
    protected void MeasureSprite()
    {
        if (Sprite.Sheet is { } sheet)
            VisualHeight = sheet.AnchorY * sheet.PixelSize;
        if (HpBar is not null)
            HpBar.Position = new Vector3(0f, VisualHeight + 0.15f, 0f);
    }

    /// <summary>Below this height an actor has fallen out of the world and is put back.</summary>
    private const float KillPlaneY = -20f;

    /// <summary>Where to put the actor back if it falls out of the world.</summary>
    protected virtual Vector3 SafePosition => Vector3.Zero;

    public override void _PhysicsProcess(double delta)
    {
        _cooldown.Tick((float)delta);
        if (GlobalPosition.Y < KillPlaneY)
        {
            GD.PushWarning($"{Name} fell out of the world at {GlobalPosition}; moving it back.");
            Mover.Stop();
            Velocity = Vector3.Zero;
            GlobalPosition = SafePosition;
        }
    }

    public bool AttackReady => _cooldown.Ready;

    /// <summary>Swings at <paramref name="target"/> if the cooldown allows. Damage applies immediately.</summary>
    public bool TryAttack(Actor target, IRandomSource rng)
    {
        if (!_cooldown.Ready || IsDead || target.IsDead)
            return false;

        var stats = Combatant.Stats.Derived;
        _cooldown.Start(stats.AttackDelay);
        Mover.Stop();
        Animation.FaceToward(target.GlobalPosition);

        // Speed the swing up when attacks come faster than the authored animation length.
        float speed = 1f;
        if (Sprite.Sheet?.HasAnimation("attack") == true)
        {
            var anim = Sprite.Sheet.Animation("attack");
            speed = MathF.Max(1f, anim.Frames / anim.Fps / stats.AttackDelay);
        }
        Animation.PlayOneShot("attack", speed);

        var result = CombatCalculator.ResolveBasicAttack(stats, target.Combatant.Stats.Derived, rng);
        target.ReceiveHit(this, result);
        return true;
    }

    public virtual void ReceiveHit(Actor attacker, AttackResult result)
    {
        if (IsDead)
            return;
        Combatant.ReceiveAttack(result);
        DamageNumber.Spawn(this, result);
        Hurt?.Invoke(attacker, result);
    }

    public float HorizontalDistanceTo(Actor other)
    {
        var d = other.GlobalPosition - GlobalPosition;
        return new Vector2(d.X, d.Z).Length();
    }

    private void UpdateHpBar()
    {
        if (HpBar is not null && Combatant is not null)
            HpBar.SetFraction(Combatant.MaxHp > 0 ? (float)Combatant.Hp / Combatant.MaxHp : 0f);
    }
}
