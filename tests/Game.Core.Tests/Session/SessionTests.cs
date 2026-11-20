using Game.Core.Session;
using Game.Core.Stats;

namespace Game.Core.Tests.Session;

public class SessionTests
{
    [Fact]
    public void MessageLog_KeepsLatestUpToCapacity()
    {
        var log = new MessageLog(capacity: 2);
        var seen = new List<string>();
        log.Added += m => seen.Add(m.Text);
        log.Add("a");
        log.Add("b", MessageKind.Loot);
        log.Add("c");
        Assert.Equal(["b", "c"], log.Messages.Select(m => m.Text));
        Assert.Equal(["a", "b", "c"], seen);
    }

    [Fact]
    public void Flags_DefaultFalse_SetRaisesChangedOnce()
    {
        var flags = new FlagStore();
        var changes = new List<(string, bool)>();
        flags.Changed += (n, v) => changes.Add((n, v));
        Assert.False(flags.Get("met_elder"));
        flags.Set("met_elder");
        flags.Set("met_elder");
        flags.Set("met_elder", false);
        Assert.False(flags.Get("met_elder"));
        Assert.Equal([("met_elder", true), ("met_elder", false)], changes);
        Assert.Throws<ArgumentException>(() => flags.Set(" "));
    }

    private static SaveData Sample() => new(
        SaveData.CurrentVersion,
        new DateTimeOffset(2026, 11, 20, 12, 0, 0, TimeSpan.Zero),
        "field01",
        new PlayerSave("Hero", 4, 17, 3, new StatsSave(9, 6, 7, 1, 8, 3), 60, 12, new PositionSave(1.5f, 0.5f, 2.5f)),
        [new InventorySlotSave(0, "potion", 3), new InventorySlotSave(5, "goo", 1)],
        new Dictionary<string, bool> { ["met_elder"] = true });

    [Fact]
    public void Save_RoundTrips()
    {
        var json = SaveSerializer.Serialize(Sample());
        var back = SaveSerializer.Deserialize(json);

        Assert.Equal(Sample().Player, back.Player);
        Assert.Equal(Sample().Inventory, back.Inventory);
        Assert.True(back.Flags["met_elder"]);
        Assert.Contains("\"player\"", json); // camelCase, readable
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("{}")]
    [InlineData("""{ "version": 1, "player": { "name": "x" } }""")]
    public void Save_RejectsCorruptFiles(string json) => Assert.Throws<FormatException>(() => SaveSerializer.Deserialize(json));

    [Fact]
    public void Save_RejectsNewerVersions()
    {
        var json = SaveSerializer.Serialize(Sample() with { Version = SaveData.CurrentVersion + 1 });
        Assert.Throws<FormatException>(() => SaveSerializer.Deserialize(json));
    }

    [Fact]
    public void Save_MissingListsBecomeEmpty()
    {
        var json = SaveSerializer.Serialize(Sample()).Replace("\"flags\"", "\"ignoredFlags\"");
        Assert.Empty(SaveSerializer.Deserialize(json).Flags);
    }

    [Fact]
    public void Progression_RestoreSetsValuesWithoutLevelUpEvent()
    {
        var p = new Progression(new ExpCurve(10, 2f, 10));
        bool leveled = false;
        p.LeveledUp += _ => leveled = true;
        p.Restore(4, 7, 5);
        Assert.Equal((4, 7L, 5), (p.Level, p.Exp, p.StatPoints));
        Assert.False(leveled);
        p.Restore(2, 9999, 0); // exp clamped below the next threshold
        Assert.Equal(19, p.Exp);
    }
}
