using Game.Core.Stats;

namespace Game.Core.Combat;

/// <summary>
/// Runtime HP/SP for anything that fights, backed by a <see cref="StatSheet"/>.
/// Raises plain C# events; Godot adapters turn them into signals and UI updates.
/// </summary>
public sealed class Combatant
{
    /// <summary>Seconds between natural regeneration ticks.</summary>
    public const float RegenInterval = 6f;

    private float _regenTimer;

    public Combatant(StatSheet stats)
    {
        Stats = stats;
        Hp = stats.Derived.MaxHp;
        Sp = stats.Derived.MaxSp;
        stats.Changed += ClampToMax;
    }

    public event Action<AttackResult>? Damaged;
    public event Action? Died;
    public event Action? VitalsChanged;

    public StatSheet Stats { get; }
    public int Hp { get; private set; }
    public int Sp { get; private set; }
    public int MaxHp => Stats.Derived.MaxHp;
    public int MaxSp => Stats.Derived.MaxSp;
    public bool IsDead => Hp <= 0;

    public void ReceiveAttack(AttackResult result)
    {
        if (IsDead)
            return;
        if (result.Landed)
            Hp = Math.Max(0, Hp - result.Damage);
        Damaged?.Invoke(result);
        VitalsChanged?.Invoke();
        if (IsDead)
            Died?.Invoke();
    }

    public void Heal(int hp, int sp = 0)
    {
        if (IsDead)
            return;
        int newHp = Math.Clamp(Hp + hp, 0, MaxHp), newSp = Math.Clamp(Sp + sp, 0, MaxSp);
        if (newHp == Hp && newSp == Sp)
            return;
        Hp = newHp;
        Sp = newSp;
        VitalsChanged?.Invoke();
    }

    public void RestoreFull()
    {
        Hp = MaxHp;
        Sp = MaxSp;
        _regenTimer = 0f;
        VitalsChanged?.Invoke();
    }

    /// <summary>Sets vitals directly (loading a save). Clamped to the current maximums.</summary>
    public void SetVitals(int hp, int sp)
    {
        Hp = Math.Clamp(hp, 0, MaxHp);
        Sp = Math.Clamp(sp, 0, MaxSp);
        VitalsChanged?.Invoke();
    }

    /// <summary>Natural regeneration: every <see cref="RegenInterval"/> seconds restore the derived regen amounts.</summary>
    public void TickRegen(float deltaSeconds)
    {
        if (IsDead)
            return;
        _regenTimer += deltaSeconds;
        while (_regenTimer >= RegenInterval)
        {
            _regenTimer -= RegenInterval;
            Heal(Stats.Derived.HpRegen, Stats.Derived.SpRegen);
        }
    }

    private void ClampToMax()
    {
        int hp = Math.Min(Hp, MaxHp), sp = Math.Min(Sp, MaxSp);
        if (hp == Hp && sp == Sp) return;
        Hp = hp;
        Sp = sp;
        VitalsChanged?.Invoke();
    }
}
