using Game.Core.Stats;

namespace Game.Core.Combat;

public enum AttackOutcome
{
    Miss,
    Hit,
    Critical,
}

public readonly record struct AttackResult(AttackOutcome Outcome, int Damage)
{
    public static AttackResult Miss => new(AttackOutcome.Miss, 0);
    public bool Landed => Outcome != AttackOutcome.Miss;
}

/// <summary>
/// Resolves one basic attack. Criticals always land, ignore defense and deal 40% more.
/// Otherwise hit chance is <c>80% + hit − flee</c>, clamped to 5–95%, and defense is subtracted (minimum 1 damage).
/// Skills will be separate resolvers built on the same <see cref="DerivedStats"/>.
/// </summary>
public static class CombatCalculator
{
    public const float CritMultiplier = 1.4f;

    public static float HitChance(DerivedStats attacker, DerivedStats defender) =>
        Math.Clamp(0.80f + (attacker.Hit - defender.Flee) / 100f, 0.05f, 0.95f);

    public static AttackResult ResolveBasicAttack(DerivedStats attacker, DerivedStats defender, IRandomSource rng)
    {
        int raw = rng.Range(attacker.AtkMin, attacker.AtkMax);

        if (rng.NextFloat() < attacker.CritChance)
            return new AttackResult(AttackOutcome.Critical, Math.Max(1, (int)MathF.Round(raw * CritMultiplier)));

        if (rng.NextFloat() >= HitChance(attacker, defender))
            return AttackResult.Miss;

        return new AttackResult(AttackOutcome.Hit, Math.Max(1, raw - defender.Def));
    }
}
