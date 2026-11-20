using Game.Core.Actors;
using Game.Core.Combat;
using Game.Core.Items;
using Game.Core.Session;
using Game.Core.Stats;
using Game.Gameplay.Items;
using Godot;

namespace Game.Gameplay.Actors;

/// <summary>
/// The player: stats, progression, inventory and RO-style orders. <see cref="Engage"/> a monster and the
/// player walks into range and keeps attacking until it dies; <see cref="PickUp"/> walks to an item and takes it.
/// Any new order replaces the previous one.
/// </summary>
public partial class PlayerCharacter : Actor
{
    /// <summary>How often to re-path toward a moving target.</summary>
    private const float ChaseRepathInterval = 0.25f;

    /// <summary>How close the player must be to pick an item up.</summary>
    private const float PickupRange = 0.9f;

    /// <summary>How close the player walks to an NPC before talking.</summary>
    private const float TalkRange = 1.6f;

    /// <summary>Seconds before a dead player gets back up at the spawn point.</summary>
    [Export] public float ReviveDelay { get; set; } = 3f;

    private IRandomSource _rng = null!;
    private Monster? _target;
    private GroundItem? _pickup;
    private Npc? _talkTo;
    private float _repathTimer;
    private float _reviveTimer;

    public PlayerDefinition Definition { get; private set; } = null!;
    public Progression Progression { get; private set; } = null!;
    public Inventory Inventory { get; private set; } = null!;
    public ItemCatalog Items { get; private set; } = null!;
    public Vector3 RespawnPoint { get; set; }
    public Monster? Target => _target;
    public override string DisplayName => Definition?.Name ?? Name;
    protected override Vector3 SafePosition => RespawnPoint;

    /// <summary>Raised when the player has walked up to an NPC it was ordered to talk to.</summary>
    public event Action<Npc>? TalkRequested;

    /// <summary>Human-readable events for the message log.</summary>
    public event Action<string, MessageKind>? Message;

    public void Configure(PlayerDefinition definition, ExpCurve curve, ItemCatalog items, IRandomSource rng)
    {
        Definition = definition;
        Items = items;
        _rng = rng;
        AttackRange = definition.AttackRange;
        Inventory = new Inventory(items);
        Progression = new Progression(curve, definition.Level, 0, definition.StatPoints);
        Progression.LeveledUp += OnLeveledUp;
        InitCombat(new StatSheet(Progression.Level, definition.BaseStats, definition.BaseAttackDelay));
        Died += _ => OnDied();
        MeasureSprite();
    }

    // ---- Orders -------------------------------------------------------------------------------

    public void Engage(Monster monster)
    {
        if (IsDead || monster.IsDead)
            return;
        ClearOrders();
        _target = monster;
    }

    public void PickUp(GroundItem item)
    {
        if (IsDead)
            return;
        ClearOrders();
        _pickup = item;
    }

    public void TalkTo(Npc npc)
    {
        if (IsDead)
            return;
        ClearOrders();
        _talkTo = npc;
    }

    public void ClearOrders()
    {
        _target = null;
        _pickup = null;
        _talkTo = null;
        _repathTimer = 0f;
    }

    // ---- Progression & items ------------------------------------------------------------------

    public void GrantExp(int amount)
    {
        if (amount <= 0 || IsDead)
            return;
        Progression.AddExp(amount);
        Message?.Invoke($"Gained {amount} base EXP.", MessageKind.Progress);
    }

    public bool TryRaiseStat(BaseStat stat)
    {
        if (Progression.TryRaise(Combatant.Stats.Base, stat) is not { } raised)
            return false;
        Combatant.Stats.SetBase(raised);
        return true;
    }

    public void UseItem(int slot)
    {
        var stack = Inventory[slot];
        switch (ItemUse.UseFromSlot(Inventory, slot, Items, Combatant))
        {
            case UseOutcome.Used:
                Message?.Invoke($"Used {Items[stack!.Value.ItemId].Name}.", MessageKind.Loot);
                break;
            case UseOutcome.NotUsable:
                Message?.Invoke($"{Items[stack!.Value.ItemId].Name} can't be used.", MessageKind.System);
                break;
        }
    }

    // ---- Save -----------------------------------------------------------------------------------

    public PlayerSave ToSave()
    {
        var s = Combatant.Stats.Base;
        var p = GlobalPosition;
        return new PlayerSave(DisplayName, Progression.Level, Progression.Exp, Progression.StatPoints,
            new StatsSave(s.Str, s.Agi, s.Vit, s.Int, s.Dex, s.Luk), Combatant.Hp, Combatant.Sp, new PositionSave(p.X, p.Y, p.Z));
    }

    /// <summary>Restores stats, vitals and position. Returns problems found (e.g. unknown items).</summary>
    public IReadOnlyList<string> ApplySave(PlayerSave save, IEnumerable<InventorySlotSave> inventory)
    {
        ClearOrders();
        Mover.Stop();
        Progression.Restore(save.Level, save.Exp, save.StatPoints);
        var b = save.BaseStats;
        Combatant.Stats.SetLevel(Progression.Level);
        Combatant.Stats.SetBase(new BaseStats(b.Str, b.Agi, b.Vit, b.Int, b.Dex, b.Luk));
        if (IsDead)
            Combatant.RestoreFull(); // loading revives
        Combatant.SetVitals(Math.Max(1, save.Hp), save.Sp);
        Sprite.Modulate = Colors.White;
        Velocity = Vector3.Zero;
        GlobalPosition = new Vector3(save.Position.X, save.Position.Y + 0.1f, save.Position.Z);
        return Inventory.Restore(inventory.Select(i => (i.Slot, new ItemStack(i.Item, i.Count))));
    }

    // ---- Per-frame ------------------------------------------------------------------------------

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
        if (_target is not null)
            TickEngage(dt);
        else if (_pickup is not null)
            TickPickup(dt);
        else if (_talkTo is not null)
            TickTalk(dt);
    }

    private void TickTalk(float dt)
    {
        if (!IsInstanceValid(_talkTo))
        {
            _talkTo = null;
            return;
        }
        var d = _talkTo!.GlobalPosition - GlobalPosition;
        if (new Vector2(d.X, d.Z).Length() > TalkRange)
        {
            Approach(_talkTo.GlobalPosition, dt);
            return;
        }
        Mover.Stop();
        Animation.FaceToward(_talkTo.GlobalPosition);
        var npc = _talkTo;
        _talkTo = null;
        TalkRequested?.Invoke(npc);
    }

    private void TickEngage(float dt)
    {
        if (!IsInstanceValid(_target) || _target!.IsDead)
        {
            _target = null;
            return;
        }

        switch (Engagement.Decide(HorizontalDistanceTo(_target), AttackRange, AttackReady))
        {
            case EngageAction.Approach:
                Approach(_target.GlobalPosition, dt);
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

    private void TickPickup(float dt)
    {
        if (!IsInstanceValid(_pickup) || _pickup!.IsQueuedForDeletion())
        {
            _pickup = null;
            return;
        }

        var d = _pickup.GlobalPosition - GlobalPosition;
        if (new Vector2(d.X, d.Z).Length() > PickupRange)
        {
            Approach(_pickup.GlobalPosition, dt);
            return;
        }

        Mover.Stop();
        var item = _pickup.Item;
        int leftover = Inventory.Add(item.Id, _pickup.Count);
        int taken = _pickup.Count - leftover;
        if (taken > 0)
            Message?.Invoke(taken > 1 ? $"Picked up {item.Name} ×{taken}." : $"Picked up {item.Name}.", MessageKind.Loot);
        if (leftover > 0)
        {
            _pickup.SetRemaining(leftover);
            Message?.Invoke("Your inventory is full.", MessageKind.System);
        }
        else
        {
            _pickup.QueueFree();
        }
        _pickup = null;
    }

    private void Approach(Vector3 point, float dt)
    {
        _repathTimer -= dt;
        if (_repathTimer <= 0f || !Mover.IsMoving)
        {
            _repathTimer = ChaseRepathInterval;
            Mover.MoveTo(point);
        }
    }

    private void OnLeveledUp(LevelUpResult result)
    {
        Combatant.Stats.SetLevel(Progression.Level);
        Combatant.RestoreFull();
        Message?.Invoke($"Base level up! Now level {Progression.Level} (+{result.StatPointsGained} stat points).", MessageKind.Progress);
    }

    private void OnDied()
    {
        ClearOrders();
        Mover.Stop();
        _reviveTimer = ReviveDelay;
        Sprite.Modulate = new Color(0.5f, 0.5f, 0.55f);
        Message?.Invoke("You have been defeated…", MessageKind.Combat);
    }

    private void Revive()
    {
        GlobalPosition = RespawnPoint;
        Velocity = Vector3.Zero;
        Sprite.Modulate = Colors.White;
        Combatant.RestoreFull();
        Message?.Invoke("You wake up at the field entrance.", MessageKind.System);
    }
}
