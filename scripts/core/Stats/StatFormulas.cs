namespace Game.Core.Stats;

/// <summary>Turns level + base stats + bonuses into <see cref="DerivedStats"/>. Swappable so job classes can use their own curves.</summary>
public interface IStatFormulas
{
    DerivedStats Compute(int level, BaseStats stats, float baseAttackDelay, StatBonus bonus);
}

/// <summary>
/// Simplified Ragnarok-style formulas:
/// STR → attack, AGI → flee and attack speed, VIT → HP, defense and HP regen,
/// INT → SP and SP regen, DEX → hit, a little attack and attack speed, LUK → crit and a little attack.
/// </summary>
public sealed class DefaultStatFormulas : IStatFormulas
{
    public static DefaultStatFormulas Instance { get; } = new();

    /// <summary>Attacks can never get faster than this delay (seconds).</summary>
    public const float MinAttackDelay = 0.25f;

    public DerivedStats Compute(int level, BaseStats baseStats, float baseAttackDelay, StatBonus bonus)
    {
        var s = baseStats + bonus.Base;

        int maxHp = (int)MathF.Floor((40 + level * 12) * (1f + s.Vit * 0.01f)) + bonus.MaxHp;
        int maxSp = (int)MathF.Floor((10 + level * 2) * (1f + s.Int * 0.01f)) + bonus.MaxSp;

        int strBonus = s.Str / 10;
        int atk = s.Str + strBonus * strBonus + s.Dex / 5 + s.Luk / 5 + bonus.Atk;
        // A small spread so hits aren't identical; weapons will widen it later.
        int atkMin = Math.Max(1, atk);
        int atkMax = Math.Max(atkMin, atk + Math.Max(1, atk / 10));

        int def = s.Vit / 2 + bonus.Def;
        int hit = level + s.Dex + bonus.Hit;
        int flee = level + s.Agi + bonus.Flee;
        float crit = Math.Clamp(0.01f + s.Luk * 0.003f + bonus.CritChance, 0f, 1f);

        float speedPercent = s.Agi * 1.0f + s.Dex * 0.25f + bonus.AttackDelayPercent;
        float delay = MathF.Max(MinAttackDelay, baseAttackDelay * (1f - speedPercent / 100f));

        int hpRegen = Math.Max(1, maxHp / 200 + s.Vit / 5);
        int spRegen = 1 + maxSp / 100 + s.Int / 6;

        return new DerivedStats(maxHp, maxSp, atkMin, atkMax, def, hit, flee, crit, delay, hpRegen, spRegen);
    }
}
