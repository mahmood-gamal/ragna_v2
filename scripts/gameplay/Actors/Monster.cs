using Game.Core.Actors;
using Game.Core.Ai;
using Game.Core.Combat;
using Game.Core.Sprites;
using Game.Gameplay.Items;
using Game.Gameplay.Physics;
using Game.Gameplay.Util;
using Godot;

namespace Game.Gameplay.Actors;

/// <summary>
/// A monster: drives its <see cref="MonsterBrain"/> each physics frame and carries out the commands.
/// The node is reused across deaths: <see cref="Respawn"/> resets it in place instead of re-instancing.
/// </summary>
public partial class Monster : Actor, IHoverable
{
    private Label3D? _nameTag;
    private MonsterBrain _brain = null!;
    private IRandomSource _rng = null!;
    private Actor? _target;
    private Tween? _fade;

    public MonsterDefinition Definition { get; private set; } = null!;
    public Vector3 SpawnPoint { get; private set; }
    public override string DisplayName => Definition?.Name ?? Name;
    protected override Vector3 SafePosition => SpawnPoint + Vector3.Up * 0.3f;

    /// <summary>Who landed the killing blow (for EXP), if anyone.</summary>
    public Actor? Killer { get; private set; }

    /// <summary>Call after the node is in the tree.</summary>
    public void Initialize(MonsterDefinition definition, SpriteSheetDefinition sheet, Actor target, IRandomSource rng)
    {
        Definition = definition;
        _target = target;
        _rng = rng;
        _brain = new MonsterBrain(definition.Behavior, rng);
        AttackRange = definition.AttackRange;
        Mover.MoveSpeed = definition.MoveSpeed;

        var shape = GetNode<CollisionShape3D>("Collision");
        shape.Shape = new CapsuleShape3D { Radius = definition.CollisionRadius, Height = Mathf.Max(definition.CollisionHeight, definition.CollisionRadius * 2f) };
        shape.Position = new Vector3(0f, 0.3f + definition.CollisionHeight / 2f, 0f);

        Sprite.Load(sheet);
        Animation.WalkReferenceSpeed = definition.MoveSpeed;
        MeasureSprite();
        Died += _ => OnDied();

        _nameTag = new Label3D
        {
            Text = $"{definition.Name}  Lv {definition.Level}",
            FontSize = 40,
            PixelSize = 0.006f,
            OutlineSize = 10,
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
            NoDepthTest = true,
            RenderPriority = 15,
            OutlineRenderPriority = 14,
            Layers = PhysicsLayers.RenderActors,
            Position = new Vector3(0f, VisualHeight + 0.4f, 0f),
            Modulate = definition.Behavior.Aggressive ? new Color(1f, 0.75f, 0.7f) : Colors.White,
            Visible = false,
        };
        AddChild(_nameTag);
    }

    public void SetHovered(bool hovered)
    {
        if (_nameTag is not null)
            _nameTag.Visible = hovered && !IsDead;
        Sprite.Modulate = hovered && !IsDead ? new Color(1.2f, 1.2f, 1.2f) : Colors.White;
    }

    public void Respawn(Vector3 position)
    {
        _fade?.Kill();
        GlobalPosition = position;
        SpawnPoint = position;
        Velocity = Vector3.Zero;
        Killer = null;
        InitCombat(Definition.CreateStatSheet());
        _brain.Reset();
        Mover.Stop();
        Sprite.Modulate = Colors.White;
        Visible = true;
        CollisionLayer = PhysicsLayers.Monsters;
        if (HpBar is not null)
            HpBar.Visible = false; // shown once hit, like RO
        SetPhysicsProcess(true);
    }

    public override void ReceiveHit(Actor attacker, AttackResult result)
    {
        if (IsDead)
            return;
        _brain.Provoke();
        if (HpBar is not null)
            HpBar.Visible = true;
        if (Combatant.Hp - (result.Landed ? result.Damage : 0) <= 0)
            Killer = attacker;
        base.ReceiveHit(attacker, result);
    }

    public override void _PhysicsProcess(double delta)
    {
        base._PhysicsProcess(delta);
        if (IsDead)
            return;

        bool targetAlive = _target is { IsDead: false };
        var input = new BrainInput(
            GlobalPosition.ToNumerics(),
            SpawnPoint.ToNumerics(),
            _target?.GlobalPosition.ToNumerics(),
            targetAlive,
            Mover.IsMoving,
            AttackReady,
            AttackRange,
            (float)delta);

        var command = _brain.Tick(input);
        switch (command.Type)
        {
            case BrainCommandType.MoveTo:
                Mover.MoveTo(command.Point.ToGodot());
                break;
            case BrainCommandType.Stop:
                Mover.Stop();
                break;
            case BrainCommandType.Attack when _target is not null:
                TryAttack(_target, _rng);
                break;
        }
        if (command.RestoreHealth)
        {
            Combatant.RestoreFull();
            if (HpBar is not null)
                HpBar.Visible = false;
        }
        if (_brain.State is BrainState.Attack && _target is not null && !Mover.IsMoving)
            Animation.FaceToward(_target.GlobalPosition);
    }

    private void OnDied()
    {
        Mover.Stop();
        SetHovered(false);
        CollisionLayer = 0; // no longer clickable
        SetPhysicsProcess(false);
        _fade?.Kill();
        _fade = CreateTween();
        _fade.TweenProperty(Sprite, "modulate", new Color(1f, 1f, 1f, 0f), 0.6f).SetDelay(0.25f);
        _fade.TweenCallback(Callable.From(() => Visible = false));
    }
}
