namespace Game.Core.Stats;

/// <summary>
/// A character's level, allocated base stats and bonus sources, with cached derived stats.
/// Bonus sources are keyed so they can be replaced or removed (e.g. "weapon", "job", "buff:blessing").
/// Optional <see cref="Overrides"/> pin specific values (used by monsters with authored HP/attack).
/// </summary>
public sealed class StatSheet
{
    private readonly Dictionary<string, StatBonus> _bonuses = new();
    private readonly IStatFormulas _formulas;
    private DerivedStats? _derived;

    public StatSheet(int level, BaseStats baseStats, float baseAttackDelay, IStatFormulas? formulas = null)
    {
        if (level < 1) throw new ArgumentOutOfRangeException(nameof(level));
        if (baseAttackDelay <= 0) throw new ArgumentOutOfRangeException(nameof(baseAttackDelay));
        Level = level;
        Base = baseStats;
        BaseAttackDelay = baseAttackDelay;
        _formulas = formulas ?? DefaultStatFormulas.Instance;
    }

    public event Action? Changed;

    public int Level { get; private set; }
    public BaseStats Base { get; private set; }
    public float BaseAttackDelay { get; }
    public DerivedOverrides Overrides { get; init; } = DerivedOverrides.None;

    public DerivedStats Derived => _derived ??= Apply(Overrides, _formulas.Compute(Level, Base, BaseAttackDelay, TotalBonus()));

    public StatBonus TotalBonus() => _bonuses.Values.Aggregate(StatBonus.None, (a, b) => a + b);

    public void SetLevel(int level)
    {
        if (level < 1) throw new ArgumentOutOfRangeException(nameof(level));
        Level = level;
        Invalidate();
    }

    public void SetBase(BaseStats stats)
    {
        Base = stats;
        Invalidate();
    }

    public void SetBonus(string source, StatBonus bonus)
    {
        _bonuses[source] = bonus;
        Invalidate();
    }

    public void RemoveBonus(string source)
    {
        if (_bonuses.Remove(source))
            Invalidate();
    }

    private void Invalidate()
    {
        _derived = null;
        Changed?.Invoke();
    }

    private static DerivedStats Apply(DerivedOverrides o, DerivedStats d) => d with
    {
        MaxHp = o.MaxHp ?? d.MaxHp,
        AtkMin = o.AtkMin ?? d.AtkMin,
        AtkMax = o.AtkMax ?? d.AtkMax,
        Def = o.Def ?? d.Def,
    };
}

/// <summary>Authored values that replace the formula result (null = use the formula).</summary>
public sealed record DerivedOverrides(int? MaxHp = null, int? AtkMin = null, int? AtkMax = null, int? Def = null)
{
    public static DerivedOverrides None { get; } = new();
}
