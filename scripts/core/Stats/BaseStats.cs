namespace Game.Core.Stats;

public enum BaseStat
{
    Str,
    Agi,
    Vit,
    Int,
    Dex,
    Luk,
}

/// <summary>The six primary stats. Immutable; use <see cref="With"/> to change one.</summary>
public readonly record struct BaseStats(int Str, int Agi, int Vit, int Int, int Dex, int Luk)
{
    public static BaseStats Zero => default;

    public static IReadOnlyList<BaseStat> All { get; } = Enum.GetValues<BaseStat>();

    public int this[BaseStat stat] => stat switch
    {
        BaseStat.Str => Str,
        BaseStat.Agi => Agi,
        BaseStat.Vit => Vit,
        BaseStat.Int => Int,
        BaseStat.Dex => Dex,
        BaseStat.Luk => Luk,
        _ => throw new ArgumentOutOfRangeException(nameof(stat)),
    };

    public BaseStats With(BaseStat stat, int value) => stat switch
    {
        BaseStat.Str => this with { Str = value },
        BaseStat.Agi => this with { Agi = value },
        BaseStat.Vit => this with { Vit = value },
        BaseStat.Int => this with { Int = value },
        BaseStat.Dex => this with { Dex = value },
        BaseStat.Luk => this with { Luk = value },
        _ => throw new ArgumentOutOfRangeException(nameof(stat)),
    };

    public static BaseStats operator +(BaseStats a, BaseStats b) =>
        new(a.Str + b.Str, a.Agi + b.Agi, a.Vit + b.Vit, a.Int + b.Int, a.Dex + b.Dex, a.Luk + b.Luk);
}
