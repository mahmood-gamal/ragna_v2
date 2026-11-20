using Game.Core.Stats;

namespace Game.Core.Tests.Stats;

public class StatTests
{
    private static readonly BaseStats Novice = new(Str: 5, Agi: 5, Vit: 5, Int: 1, Dex: 5, Luk: 1);

    [Fact]
    public void BaseStats_IndexerAndWith()
    {
        Assert.Equal(5, Novice[BaseStat.Vit]);
        var raised = Novice.With(BaseStat.Luk, 9);
        Assert.Equal(9, raised.Luk);
        Assert.Equal(1, Novice.Luk);
        Assert.Equal(new BaseStats(6, 6, 6, 2, 6, 2), Novice + new BaseStats(1, 1, 1, 1, 1, 1));
    }

    [Fact]
    public void Formulas_MoreStatsGiveBetterNumbers()
    {
        var f = DefaultStatFormulas.Instance;
        var weak = f.Compute(1, Novice, 1f, StatBonus.None);

        Assert.True(f.Compute(1, Novice.With(BaseStat.Vit, 30), 1f, StatBonus.None).MaxHp > weak.MaxHp);
        Assert.True(f.Compute(1, Novice.With(BaseStat.Str, 30), 1f, StatBonus.None).AtkMin > weak.AtkMin);
        Assert.True(f.Compute(1, Novice.With(BaseStat.Agi, 30), 1f, StatBonus.None).AttackDelay < weak.AttackDelay);
        Assert.True(f.Compute(1, Novice.With(BaseStat.Agi, 30), 1f, StatBonus.None).Flee > weak.Flee);
        Assert.True(f.Compute(1, Novice.With(BaseStat.Dex, 30), 1f, StatBonus.None).Hit > weak.Hit);
        Assert.True(f.Compute(1, Novice.With(BaseStat.Luk, 30), 1f, StatBonus.None).CritChance > weak.CritChance);
        Assert.True(f.Compute(1, Novice.With(BaseStat.Int, 30), 1f, StatBonus.None).MaxSp > weak.MaxSp);
        Assert.True(f.Compute(10, Novice, 1f, StatBonus.None).MaxHp > weak.MaxHp);
    }

    [Fact]
    public void Formulas_AttackDelayHasAFloor()
    {
        var d = DefaultStatFormulas.Instance.Compute(99, new BaseStats(1, 99, 1, 1, 99, 1), 0.5f, new StatBonus(AttackDelayPercent: 90));
        Assert.Equal(DefaultStatFormulas.MinAttackDelay, d.AttackDelay);
    }

    [Fact]
    public void Formulas_AtkRangeIsOrdered()
    {
        var d = DefaultStatFormulas.Instance.Compute(1, BaseStats.Zero, 1f, StatBonus.None);
        Assert.True(d.AtkMin >= 1);
        Assert.True(d.AtkMax >= d.AtkMin);
    }

    [Fact]
    public void StatSheet_BonusesStackByKeyAndCanBeRemoved()
    {
        var sheet = new StatSheet(1, Novice, 1f);
        int baseHp = sheet.Derived.MaxHp;
        int changes = 0;
        sheet.Changed += () => changes++;

        sheet.SetBonus("armor", new StatBonus(MaxHp: 50, Def: 3));
        sheet.SetBonus("buff", new StatBonus(Base: new BaseStats(Vit: 10, Str: 0, Agi: 0, Int: 0, Dex: 0, Luk: 0)));
        Assert.True(sheet.Derived.MaxHp > baseHp + 50);

        sheet.SetBonus("armor", new StatBonus(MaxHp: 10)); // replaces, doesn't add
        sheet.RemoveBonus("buff");
        Assert.Equal(baseHp + 10, sheet.Derived.MaxHp);
        Assert.Equal(4, changes);
    }

    [Fact]
    public void StatSheet_OverridesPinAuthoredValues()
    {
        var sheet = new StatSheet(3, Novice, 1.5f) { Overrides = new DerivedOverrides(MaxHp: 77, AtkMin: 4, AtkMax: 6, Def: 2) };
        Assert.Equal(77, sheet.Derived.MaxHp);
        Assert.Equal((4, 6, 2), (sheet.Derived.AtkMin, sheet.Derived.AtkMax, sheet.Derived.Def));
    }

    [Fact]
    public void StatSheet_LevelAndBaseChangesRecompute()
    {
        var sheet = new StatSheet(1, Novice, 1f);
        int hp = sheet.Derived.MaxHp;
        sheet.SetLevel(5);
        Assert.True(sheet.Derived.MaxHp > hp);
        hp = sheet.Derived.MaxHp;
        sheet.SetBase(Novice.With(BaseStat.Vit, 50));
        Assert.True(sheet.Derived.MaxHp > hp);
    }

    [Fact]
    public void StatSheet_RejectsBadInput()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new StatSheet(0, Novice, 1f));
        Assert.Throws<ArgumentOutOfRangeException>(() => new StatSheet(1, Novice, 0f));
    }
}
