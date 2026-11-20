using Game.Core.Stats;

namespace Game.Core.Tests.Stats;

public class ProgressionTests
{
    private static readonly ExpCurve Curve = new(Base: 10, Growth: 2f, MaxLevel: 5); // 10, 20, 40, 80

    [Fact]
    public void ExpCurve_GrowsGeometrically()
    {
        Assert.Equal(10, Curve.ToNextLevel(1));
        Assert.Equal(40, Curve.ToNextLevel(3));
        Assert.Equal(long.MaxValue, Curve.ToNextLevel(5));
    }

    [Fact]
    public void AddExp_BelowThreshold_NoLevelUp()
    {
        var p = new Progression(Curve);
        Assert.Equal(default, p.AddExp(9));
        Assert.Equal(1, p.Level);
        Assert.Equal(9, p.Exp);
        Assert.Equal(0.9f, p.LevelProgress, 3);
    }

    [Fact]
    public void AddExp_CarriesOverAndCanGainSeveralLevels()
    {
        var p = new Progression(Curve);
        LevelUpResult? raised = null;
        p.LeveledUp += r => raised = r;

        var result = p.AddExp(35); // 10 -> L2, 20 -> L3, 5 left

        Assert.Equal(3, p.Level);
        Assert.Equal(5, p.Exp);
        int expectedPoints = Progression.StatPointsForReaching(2) + Progression.StatPointsForReaching(3);
        Assert.Equal(new LevelUpResult(2, expectedPoints), result);
        Assert.Equal(result, raised);
        Assert.Equal(expectedPoints, p.StatPoints);
    }

    [Fact]
    public void AddExp_StopsAtMaxLevel()
    {
        var p = new Progression(Curve);
        p.AddExp(100_000);
        Assert.Equal(5, p.Level);
        Assert.True(p.IsMaxLevel);
        Assert.Equal(0, p.Exp);
        Assert.Equal(1f, p.LevelProgress);
        Assert.Equal(default, p.AddExp(10));
    }

    [Fact]
    public void AddExp_IgnoresNonPositive() => Assert.Equal(default, new Progression(Curve).AddExp(-5));

    [Theory]
    [InlineData(1, 2)]
    [InlineData(10, 2)]
    [InlineData(11, 3)]
    [InlineData(50, 6)]
    public void RaiseCost_GrowsEveryTenPoints(int value, int cost) => Assert.Equal(cost, Progression.RaiseCost(value));

    [Fact]
    public void TryRaise_SpendsPointsWhenAffordable()
    {
        var p = new Progression(Curve, statPoints: 3);
        var stats = new BaseStats(1, 1, 1, 1, 1, 1);

        var raised = p.TryRaise(stats, BaseStat.Str);
        Assert.Equal(2, raised?.Str);
        Assert.Equal(1, p.StatPoints);

        Assert.Null(p.TryRaise(raised!.Value, BaseStat.Str)); // costs 2, only 1 left
        Assert.Equal(1, p.StatPoints);
    }

    [Fact]
    public void TryRaise_CapsAt99()
    {
        var p = new Progression(Curve, statPoints: 100);
        Assert.Null(p.TryRaise(new BaseStats(99, 1, 1, 1, 1, 1), BaseStat.Str));
    }
}
