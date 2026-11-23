namespace Game.Core.Stats;

/// <summary>EXP needed per level: <c>round(Base × Growth^(level-1))</c> to go from level to level+1.</summary>
public sealed record ExpCurve(int Base = 15, float Growth = 1.35f, int MaxLevel = 99)
{
    public long ToNextLevel(int level) =>
        level >= MaxLevel ? long.MaxValue : (long)MathF.Round(Base * MathF.Pow(Growth, level - 1));
}

public readonly record struct LevelUpResult(int LevelsGained, int StatPointsGained);

/// <summary>
/// Base level, EXP and unspent stat points. Points are granted per level reached
/// (<c>level / 5 + 3</c>) and spent to raise a base stat (cost <c>(value - 1) / 10 + 2</c>).
/// </summary>
public sealed class Progression
{
    public const int MaxBaseStat = 99;

    private readonly ExpCurve _curve;

    public Progression(ExpCurve curve, int level = 1, long exp = 0, int statPoints = 0)
    {
        _curve = curve;
        Level = Math.Clamp(level, 1, curve.MaxLevel);
        Exp = Math.Max(0, exp);
        StatPoints = Math.Max(0, statPoints);
    }

    public event Action<LevelUpResult>? LeveledUp;
    public event Action? Changed;

    public int Level { get; private set; }
    public long Exp { get; private set; }
    public int StatPoints { get; private set; }

    public long ExpToNext => _curve.ToNextLevel(Level);
    public bool IsMaxLevel => Level >= _curve.MaxLevel;

    /// <summary>0–1 progress through the current level, for the EXP bar.</summary>
    public float LevelProgress => IsMaxLevel ? 1f : (float)Exp / ExpToNext;

    public static int StatPointsForReaching(int level) => level / 5 + 3;

    /// <summary>Sets level, EXP and points directly (loading a save). Raises <see cref="Changed"/>, not <see cref="LeveledUp"/>.</summary>
    public void Restore(int level, long exp, int statPoints)
    {
        Level = Math.Clamp(level, 1, _curve.MaxLevel);
        Exp = IsMaxLevel ? 0 : Math.Clamp(exp, 0, ExpToNext - 1);
        StatPoints = Math.Max(0, statPoints);
        Changed?.Invoke();
    }

    public static int RaiseCost(int currentValue) => Math.Max(0, currentValue - 1) / 10 + 2;

    public LevelUpResult AddExp(long amount)
    {
        if (amount <= 0 || IsMaxLevel)
            return default;

        Exp += amount;
        int levels = 0, points = 0;
        while (!IsMaxLevel && Exp >= ExpToNext)
        {
            Exp -= ExpToNext;
            Level++;
            levels++;
            int gained = StatPointsForReaching(Level);
            points += gained;
            StatPoints += gained;
        }
        if (IsMaxLevel)
            Exp = 0;

        var result = new LevelUpResult(levels, points);
        if (levels > 0)
            LeveledUp?.Invoke(result);
        Changed?.Invoke();
        return result;
    }

    /// <summary>Spends points to raise <paramref name="stat"/> by one. Returns the new stats, or null if not affordable.</summary>
    public BaseStats? TryRaise(BaseStats stats, BaseStat stat)
    {
        int value = stats[stat];
        int cost = RaiseCost(value);
        if (value >= MaxBaseStat || cost > StatPoints)
            return null;
        StatPoints -= cost;
        Changed?.Invoke();
        return stats.With(stat, value + 1);
    }
}
