using Game.Core.Actors;
using Game.Core.Map;

namespace Game.Core.Tests.Actors;

public class DefinitionTests
{
    [Fact]
    public void Monster_ParsesAllFieldsAndBuildsStats()
    {
        var m = MonsterDefinition.Parse("""
            {
              "id": "jelly", "name": "Jelly", "sprite": "res://data/sprites/jelly.json", "level": 3,
              "baseStats": { "str": 2, "agi": 4, "dex": 6, "luk": 10 },
              "maxHp": 40, "atk": [5, 8], "def": 1, "baseAttackDelay": 1.6,
              "moveSpeed": 2, "attackRange": 1.1,
              "behavior": { "aggressive": true, "aggroRadius": 6, "leashRadius": 9 },
              "expReward": 6, "respawnSeconds": 8, "collisionRadius": 0.4, "collisionHeight": 0.8,
              "drops": [ { "item": "jelly_goo", "chance": 0.5 } ]
            }
            """);

        Assert.Equal("Jelly", m.Name);
        Assert.Equal(3, m.Level);
        Assert.Equal(4, m.BaseStats.Agi);
        Assert.Equal(1, m.BaseStats.Vit); // default
        Assert.True(m.Behavior.Aggressive);
        Assert.Equal(6f, m.Behavior.AggroRadius);
        Assert.Equal(4f, m.Behavior.WanderRadius); // default kept
        Assert.Equal(new DropEntry("jelly_goo", 0.5f), Assert.Single(m.Drops));

        var d = m.CreateStatSheet().Derived;
        Assert.Equal((40, 5, 8, 1), (d.MaxHp, d.AtkMin, d.AtkMax, d.Def));
    }

    [Fact]
    public void Monster_UsesDefaultsForOptionalFields()
    {
        var m = MonsterDefinition.Parse("""{ "id": "x", "sprite": "res://s.json" }""");
        Assert.Equal("x", m.Name);
        Assert.Equal(1, m.Level);
        Assert.Equal(new Game.Core.Stats.DerivedOverrides(), m.Overrides);
        Assert.Empty(m.Drops);
    }

    [Theory]
    [InlineData("""{ "sprite": "s" }""")]
    [InlineData("""{ "id": "x" }""")]
    [InlineData("""{ "id": "x", "sprite": "s", "atk": [9, 2] }""")]
    [InlineData("""{ "id": "x", "sprite": "s", "atk": [1] }""")]
    [InlineData("nope")]
    public void Monster_RejectsInvalid(string json) =>
        Assert.Throws<FormatException>(() => MonsterDefinition.Parse(json));

    [Fact]
    public void Player_Parses()
    {
        var p = PlayerDefinition.Parse("""
            { "name": "Hero", "sprite": "res://p.json", "level": 2, "baseStats": { "str": 9 }, "statPoints": 4, "attackRange": 1.7 }
            """);
        Assert.Equal(("Hero", 2, 9, 4, 1.7f), (p.Name, p.Level, p.BaseStats.Str, p.StatPoints, p.AttackRange));
        Assert.Equal(1f, p.BaseAttackDelay);
    }

    [Fact]
    public void Map_ParsesMonsterSpawns()
    {
        var map = MapParser.Parse("""
            { "spawn": {"x":0,"z":0}, "rows": ["g1 g1", "g1 g1"],
              "monsters": [ { "monster": "jelly", "x": 1, "z": 1, "radius": 2, "count": 3 } ] }
            """, TestData.Tiles);
        Assert.Equal(new SpawnDefinition("jelly", 1, 1, 2f, 3), Assert.Single(map.MonsterSpawns));
    }

    [Theory]
    [InlineData("""[ { "monster": "jelly", "x": 5, "z": 0 } ]""")]
    [InlineData("""[ { "monster": "", "x": 0, "z": 0 } ]""")]
    [InlineData("""[ { "monster": "jelly", "x": 0, "z": 0, "count": 0 } ]""")]
    public void Map_RejectsBadSpawns(string monsters) =>
        Assert.Throws<MapFormatException>(() => MapParser.Parse(
            $$"""{ "spawn": {"x":0,"z":0}, "rows": ["g1 g1"], "monsters": {{monsters}} }""", TestData.Tiles));
}
