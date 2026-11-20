namespace Game.Core.Stats;

/// <summary>
/// Combat-facing numbers. Combat only ever reads these, so anything that changes combat
/// (equipment, job classes, skills, buffs) does it by contributing a <see cref="StatBonus"/>.
/// </summary>
/// <param name="CritChance">0–1.</param>
/// <param name="AttackDelay">Seconds between basic attacks.</param>
public sealed record DerivedStats(
    int MaxHp,
    int MaxSp,
    int AtkMin,
    int AtkMax,
    int Def,
    int Hit,
    int Flee,
    float CritChance,
    float AttackDelay,
    int HpRegen,
    int SpRegen)
{
    public float AttacksPerSecond => 1f / AttackDelay;
}

/// <summary>
/// An additive contribution to stats from one source (equipment, job, skill, buff…).
/// <see cref="AttackDelayPercent"/> is a percentage reduction: 10 means 10% faster attacks.
/// </summary>
public sealed record StatBonus(
    BaseStats Base = default,
    int MaxHp = 0,
    int MaxSp = 0,
    int Atk = 0,
    int Def = 0,
    int Hit = 0,
    int Flee = 0,
    float CritChance = 0f,
    float AttackDelayPercent = 0f)
{
    public static StatBonus None { get; } = new();

    public static StatBonus operator +(StatBonus a, StatBonus b) => new(
        a.Base + b.Base, a.MaxHp + b.MaxHp, a.MaxSp + b.MaxSp, a.Atk + b.Atk, a.Def + b.Def,
        a.Hit + b.Hit, a.Flee + b.Flee, a.CritChance + b.CritChance, a.AttackDelayPercent + b.AttackDelayPercent);
}
