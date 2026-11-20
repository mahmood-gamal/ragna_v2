using Game.Core.Combat;
using Game.Core.Stats;

namespace Game.Core.Tests.Combat;

public class CombatTests
{
    private static DerivedStats Stats(int atkMin = 10, int atkMax = 12, int def = 0, int hit = 20, int flee = 10, float crit = 0f) =>
        new(MaxHp: 100, MaxSp: 10, atkMin, atkMax, def, hit, flee, crit, AttackDelay: 1f, HpRegen: 1, SpRegen: 1);

    [Fact]
    public void HitChance_IsClamped()
    {
        Assert.Equal(0.9f, CombatCalculator.HitChance(Stats(hit: 20), Stats(flee: 10)), 3);
        Assert.Equal(0.95f, CombatCalculator.HitChance(Stats(hit: 200), Stats(flee: 0)), 3);
        Assert.Equal(0.05f, CombatCalculator.HitChance(Stats(hit: 0), Stats(flee: 200)), 3);
    }

    [Fact]
    public void Hit_SubtractsDefense()
    {
        // ints: raw damage 11; floats: crit roll 0.5 (no crit), hit roll 0.1 (hits)
        var r = CombatCalculator.ResolveBasicAttack(Stats(crit: 0.01f), Stats(def: 4), new FakeRandom([0.5f, 0.1f], [11]));
        Assert.Equal(new AttackResult(AttackOutcome.Hit, 7), r);
    }

    [Fact]
    public void Hit_AlwaysDealsAtLeastOne()
    {
        var r = CombatCalculator.ResolveBasicAttack(Stats(), Stats(def: 500), new FakeRandom([0.5f, 0.1f], [10]));
        Assert.Equal(1, r.Damage);
    }

    [Fact]
    public void Miss_WhenRollAboveHitChance()
    {
        var r = CombatCalculator.ResolveBasicAttack(Stats(), Stats(), new FakeRandom([0.5f, 0.95f]));
        Assert.Equal(AttackResult.Miss, r);
        Assert.False(r.Landed);
    }

    [Fact]
    public void Critical_IgnoresFleeAndDefenseAndMultiplies()
    {
        var r = CombatCalculator.ResolveBasicAttack(Stats(crit: 0.5f, hit: 0), Stats(def: 50, flee: 999), new FakeRandom([0.1f], [10]));
        Assert.Equal(new AttackResult(AttackOutcome.Critical, 14), r);
    }

    [Fact]
    public void Combatant_TakesDamageAndDies()
    {
        var c = new Combatant(new StatSheet(1, new BaseStats(1, 1, 1, 1, 1, 1), 1f) { Overrides = new(MaxHp: 20) });
        var damaged = new List<AttackResult>();
        int deaths = 0;
        c.Damaged += damaged.Add;
        c.Died += () => deaths++;

        c.ReceiveAttack(new AttackResult(AttackOutcome.Hit, 15));
        Assert.Equal(5, c.Hp);
        c.ReceiveAttack(AttackResult.Miss);
        Assert.Equal(5, c.Hp);
        c.ReceiveAttack(new AttackResult(AttackOutcome.Hit, 15));
        Assert.Equal(0, c.Hp);
        Assert.True(c.IsDead);
        c.ReceiveAttack(new AttackResult(AttackOutcome.Hit, 15)); // ignored once dead

        Assert.Equal(3, damaged.Count);
        Assert.Equal(1, deaths);
    }

    [Fact]
    public void Combatant_HealClampsAndDeadCannotHeal()
    {
        var c = new Combatant(new StatSheet(1, new BaseStats(1, 1, 1, 1, 1, 1), 1f) { Overrides = new(MaxHp: 20) });
        c.ReceiveAttack(new AttackResult(AttackOutcome.Hit, 10));
        c.Heal(100);
        Assert.Equal(20, c.Hp);

        c.ReceiveAttack(new AttackResult(AttackOutcome.Hit, 50));
        c.Heal(5);
        Assert.Equal(0, c.Hp);
        c.RestoreFull();
        Assert.Equal(20, c.Hp);
    }

    [Fact]
    public void Combatant_RegenTicksEverySixSeconds()
    {
        var sheet = new StatSheet(1, new BaseStats(1, 1, 1, 1, 1, 1), 1f) { Overrides = new(MaxHp: 100) };
        var c = new Combatant(sheet);
        c.ReceiveAttack(new AttackResult(AttackOutcome.Hit, 50));

        c.TickRegen(5.9f);
        Assert.Equal(50, c.Hp);
        c.TickRegen(0.2f);
        Assert.Equal(50 + sheet.Derived.HpRegen, c.Hp);
    }

    [Fact]
    public void Combatant_LosingMaxHpClampsCurrent()
    {
        var sheet = new StatSheet(1, new BaseStats(1, 1, 1, 1, 1, 1), 1f);
        sheet.SetBonus("ring", new StatBonus(MaxHp: 100));
        var c = new Combatant(sheet);
        Assert.Equal(sheet.Derived.MaxHp, c.Hp);
        sheet.RemoveBonus("ring");
        Assert.Equal(sheet.Derived.MaxHp, c.Hp);
    }

    [Fact]
    public void Cooldown_ReadyAfterDelay()
    {
        var cd = new AttackCooldown();
        Assert.True(cd.Ready);
        cd.Start(1f);
        cd.Tick(0.6f);
        Assert.False(cd.Ready);
        cd.Tick(0.5f);
        Assert.True(cd.Ready);
    }

    [Theory]
    [InlineData(3f, 1.5f, true, EngageAction.Approach)]
    [InlineData(1f, 1.5f, true, EngageAction.Attack)]
    [InlineData(1f, 1.5f, false, EngageAction.Hold)]
    public void Engagement_Decides(float distance, float range, bool ready, EngageAction expected) =>
        Assert.Equal(expected, Engagement.Decide(distance, range, ready));
}
