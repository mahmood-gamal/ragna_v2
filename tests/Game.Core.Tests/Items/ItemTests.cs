using Game.Core.Actors;
using Game.Core.Combat;
using Game.Core.Items;
using Game.Core.Stats;

namespace Game.Core.Tests.Items;

public class ItemTests
{
    internal static ItemCatalog Catalog() => ItemCatalog.Parse("""
        { "items": [
          { "id": "potion", "name": "Red Potion", "type": "consumable", "maxStack": 5, "effect": { "healHp": 30 }, "icon": "res://p.png" },
          { "id": "goo", "name": "Goo", "type": "etc" },
          { "id": "sword", "type": "equipment", "equip": { "slot": "weapon" } }
        ] }
        """);

    [Fact]
    public void Catalog_ParsesWithDefaults()
    {
        var c = Catalog();
        Assert.Equal(30, c["potion"].Effect.HealHp);
        Assert.True(c["potion"].IsUsable);
        Assert.False(c["goo"].IsUsable);
        Assert.Equal(99, c["goo"].MaxStack);
        Assert.Equal(1, c["sword"].MaxStack);
        Assert.Equal("sword", c["sword"].Name);
    }

    [Theory]
    [InlineData("""{ "items": [] }""")]
    [InlineData("""{ "items": [ { "name": "x" } ] }""")]
    [InlineData("""{ "items": [ { "id": "a" }, { "id": "a" } ] }""")]
    [InlineData("[")]
    public void Catalog_RejectsInvalid(string json) => Assert.Throws<FormatException>(() => ItemCatalog.Parse(json));

    [Fact]
    public void Add_StacksThenUsesEmptySlots()
    {
        var inv = new Inventory(Catalog(), 2, 2);
        Assert.Equal(0, inv.Add("potion", 3));
        Assert.Equal(0, inv.Add("potion", 4)); // 3+2 in slot 0, 2 in slot 1
        Assert.Equal(new ItemStack("potion", 5), inv[0]);
        Assert.Equal(new ItemStack("potion", 2), inv[1]);
        Assert.Equal(7, inv.CountOf("potion"));
    }

    [Fact]
    public void Add_ReturnsLeftoverWhenFull()
    {
        var inv = new Inventory(Catalog(), 1, 2);
        inv.Add("goo", 1);
        Assert.Equal(4, inv.Add("potion", 9));
        Assert.Equal(new ItemStack("potion", 5), inv[1]);
    }

    [Fact]
    public void Add_UnknownItemThrows() => Assert.Throws<KeyNotFoundException>(() => new Inventory(Catalog()).Add("nope", 1));

    [Fact]
    public void Changed_FiresOnlyWhenSomethingChanged()
    {
        var inv = new Inventory(Catalog(), 1, 1);
        int changes = 0;
        inv.Changed += () => changes++;
        inv.Add("potion", 5);
        inv.Add("goo", 1); // full: nothing changes
        Assert.Equal(1, changes);
    }

    [Fact]
    public void RemoveAt_ClearsEmptySlot()
    {
        var inv = new Inventory(Catalog());
        inv.Add("potion", 2);
        Assert.Equal(2, inv.RemoveAt(0, 5));
        Assert.Null(inv[0]);
        Assert.Equal(0, inv.RemoveAt(0));
    }

    [Fact]
    public void Move_SwapsDifferentItemsAndMergesSameItems()
    {
        var inv = new Inventory(Catalog());
        inv.Add("potion", 4);
        inv.Add("goo", 1);
        inv.Move(0, 1);
        Assert.Equal("goo", inv[0]?.ItemId);
        Assert.Equal("potion", inv[1]?.ItemId);

        inv.Move(1, 5);
        Assert.Null(inv[1]);
        Assert.Equal(4, inv[5]?.Count);

        inv.Add("potion", 1); // fills slot 5 to max 5
        inv.Add("potion", 3); // new stack in slot 1
        inv.Move(1, 5);       // target is full: nothing moves
        Assert.Equal(3, inv[1]?.Count);

        inv.RemoveAt(5, 2);   // slot 5 = 3
        inv.Move(1, 5);       // merge 2 of 3
        Assert.Equal(5, inv[5]?.Count);
        Assert.Equal(1, inv[1]?.Count);
    }

    [Fact]
    public void RestoreAndContents_RoundTrip()
    {
        var inv = new Inventory(Catalog());
        inv.Add("potion", 3);
        inv.Add("goo", 2);
        inv.Move(1, 10);
        var saved = inv.Contents().ToList();

        var other = new Inventory(Catalog());
        var problems = other.Restore(saved.Append((99, new ItemStack("potion", 1))).Append((3, new ItemStack("ghost", 1))));

        Assert.Equal(saved, other.Contents().ToList());
        Assert.Equal(2, problems.Count);
    }

    [Fact]
    public void Loot_RollsEachEntry()
    {
        var drops = new[] { new DropEntry("goo", 0.5f, 1, 3), new DropEntry("potion", 0.1f) };
        var loot = Loot.Roll(drops, new FakeRandom([0.2f, 0.5f], [2]));
        Assert.Equal([new ItemStack("goo", 2)], loot);
    }

    [Fact]
    public void Use_HealsAndConsumes()
    {
        var catalog = Catalog();
        var inv = new Inventory(catalog);
        inv.Add("potion", 2);
        inv.Add("goo", 1);
        var user = new Combatant(new StatSheet(1, new BaseStats(1, 1, 1, 1, 1, 1), 1f) { Overrides = new(MaxHp: 100) });
        user.ReceiveAttack(new AttackResult(AttackOutcome.Hit, 50));

        Assert.Equal(UseOutcome.Used, ItemUse.UseFromSlot(inv, 0, catalog, user));
        Assert.Equal(80, user.Hp);
        Assert.Equal(1, inv[0]?.Count);
        Assert.Equal(UseOutcome.NotUsable, ItemUse.UseFromSlot(inv, 1, catalog, user));
        Assert.Equal(UseOutcome.Empty, ItemUse.UseFromSlot(inv, 7, catalog, user));
    }
}
