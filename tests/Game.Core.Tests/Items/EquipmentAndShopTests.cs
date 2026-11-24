using Game.Core.Actors;
using Game.Core.Dialogue;
using Game.Core.Items;
using Game.Core.Session;
using Game.Core.Stats;

namespace Game.Core.Tests.Items;

public class EquipmentAndShopTests
{
    private static ItemCatalog Catalog() => ItemCatalog.Parse("""
        { "items": [
          { "id": "potion", "type": "consumable", "maxStack": 10, "price": 50, "effect": { "healHp": 30 } },
          { "id": "goo", "type": "etc", "price": 7 },
          { "id": "pebble", "type": "etc" },
          { "id": "knife", "type": "equipment", "price": 100, "equip": { "slot": "weapon", "atk": 5, "aspd": 10 } },
          { "id": "club", "type": "equipment", "price": 150, "equip": { "slot": "weapon", "atk": 12, "aspd": -15, "requiredLevel": 3 } },
          { "id": "shirt", "type": "equipment", "price": 80, "equip": { "slot": "armor", "def": 3, "maxHp": 10, "vit": 1 } },
          { "id": "charm", "type": "equipment", "equip": { "slot": "accessory", "luk": 3, "crit": 5 } }
        ] }
        """);

    // ---- catalog -------------------------------------------------------------------------------

    [Fact]
    public void Catalog_ParsesEquipmentAndPrices()
    {
        var c = Catalog();
        var club = c["club"];
        Assert.True(club.IsEquipment);
        Assert.Equal(EquipSlot.Weapon, club.Equip!.Slot);
        Assert.Equal(3, club.Equip.RequiredLevel);
        Assert.Equal(12, club.Equip.Bonus.Atk);
        Assert.Equal(-15f, club.Equip.Bonus.AttackDelayPercent);
        Assert.Equal(1, c["shirt"].Equip!.Bonus.Base.Vit);
        Assert.Equal(0.05f, c["charm"].Equip!.Bonus.CritChance, 3);
        Assert.Equal(1, c["charm"].Equip!.RequiredLevel);
        Assert.Equal(75, club.SellPrice);
        Assert.False(c["pebble"].IsSellable);
        Assert.False(c["charm"].IsSellable);
    }

    [Theory]
    [InlineData("""{ "items": [ { "id": "s", "type": "equipment" } ] }""")]
    [InlineData("""{ "items": [ { "id": "s", "type": "etc", "equip": { "slot": "weapon" } } ] }""")]
    [InlineData("""{ "items": [ { "id": "s", "type": "equipment", "equip": { "atk": 1 } } ] }""")]
    [InlineData("""{ "items": [ { "id": "s", "type": "equipment", "equip": { "slot": "tail" } } ] }""")]
    [InlineData("""{ "items": [ { "id": "s", "type": "etc", "price": -1 } ] }""")]
    public void Catalog_RejectsBadEquipment(string json) => Assert.Throws<FormatException>(() => ItemCatalog.Parse(json));

    // ---- equipment -----------------------------------------------------------------------------

    private static (ItemCatalog, Inventory, Equipment) Setup(int columns = 3, int rows = 2)
    {
        var c = Catalog();
        return (c, new Inventory(c, columns, rows), new Equipment(c));
    }

    [Fact]
    public void Equip_MovesItemOutOfBagAndAddsBonus()
    {
        var (_, inv, eq) = Setup();
        inv.Add("knife", 1);
        int changes = 0;
        eq.Changed += () => changes++;

        Assert.Equal(EquipOutcome.Equipped, eq.Equip(inv, 0, level: 1));

        Assert.Null(inv[0]);
        Assert.Equal("knife", eq[EquipSlot.Weapon]!.Id);
        Assert.Equal(5, eq.TotalBonus.Atk);
        Assert.Equal(1, changes);
    }

    [Fact]
    public void Equip_SwapPutsOldItemInTheSameBagSlot()
    {
        var (_, inv, eq) = Setup();
        inv.Add("knife", 1);
        inv.Add("potion", 1);
        inv.Add("club", 1);
        eq.Equip(inv, 0, 5);

        Assert.Equal(EquipOutcome.Equipped, eq.Equip(inv, 2, 5));

        Assert.Equal("club", eq[EquipSlot.Weapon]!.Id);
        Assert.Equal("knife", inv[2]!.Value.ItemId);
        Assert.Equal(12, eq.TotalBonus.Atk);
    }

    [Fact]
    public void Equip_SwapWorksWithAFullBag()
    {
        var (_, inv, eq) = Setup(1, 1);
        inv.Add("knife", 1);
        eq.Equip(inv, 0, 1);
        inv.Add("knife", 1); // a second knife fills the only slot
        Assert.True(inv.IsFull);

        Assert.Equal(EquipOutcome.Equipped, eq.Equip(inv, 0, 1));
        Assert.Equal("knife", inv[0]!.Value.ItemId);
    }

    [Fact]
    public void Equip_ChecksTypeLevelAndEmptySlots()
    {
        var (_, inv, eq) = Setup();
        inv.Add("club", 1);
        inv.Add("goo", 1);

        Assert.Equal(EquipOutcome.LevelTooLow, eq.Equip(inv, 0, level: 2));
        Assert.Equal(EquipOutcome.NotEquipment, eq.Equip(inv, 1, 2));
        Assert.Equal(EquipOutcome.Empty, eq.Equip(inv, 5, 2));
        Assert.Equal("club", inv[0]!.Value.ItemId);
        Assert.Null(eq[EquipSlot.Weapon]);
    }

    [Fact]
    public void Unequip_ReturnsItemAndFailsWhenBagIsFull()
    {
        var (_, inv, eq) = Setup(1, 1);
        inv.Add("shirt", 1);
        eq.Equip(inv, 0, 1);
        inv.Add("goo", 1);

        Assert.False(eq.Unequip(EquipSlot.Armor, inv));
        Assert.Equal("shirt", eq[EquipSlot.Armor]!.Id);

        inv.RemoveAt(0, 1);
        Assert.True(eq.Unequip(EquipSlot.Armor, inv));
        Assert.Equal("shirt", inv[0]!.Value.ItemId);
        Assert.Equal(StatBonus.None, eq.TotalBonus);
    }

    [Fact]
    public void Unequip_PrefersTheRequestedBagSlot()
    {
        var (_, inv, eq) = Setup();
        inv.Add("shirt", 1);
        eq.Equip(inv, 0, 1);

        Assert.True(eq.Unequip(EquipSlot.Armor, inv, bagSlot: 4));
        Assert.Equal("shirt", inv[4]!.Value.ItemId);
    }

    [Fact]
    public void EquipmentBonus_ReachesDerivedStats()
    {
        var (_, inv, eq) = Setup();
        var sheet = new StatSheet(1, new BaseStats(5, 5, 5, 1, 5, 1), 1f);
        var bare = sheet.Derived;
        inv.Add("knife", 1);
        inv.Add("shirt", 1);
        eq.Equip(inv, 0, 1);
        eq.Equip(inv, 1, 1);

        sheet.SetBonus("equipment", eq.TotalBonus);

        Assert.Equal(bare.AtkMin + 5, sheet.Derived.AtkMin);
        Assert.True(sheet.Derived.Def > bare.Def + 2);       // +3 def, and +1 vit may round
        Assert.True(sheet.Derived.MaxHp > bare.MaxHp + 10);  // flat +10 and +1 vit
        Assert.True(sheet.Derived.AttackDelay < bare.AttackDelay); // the knife is quick
    }

    [Fact]
    public void Equipment_SaveRoundTripAndRestoreSkipsBadEntries()
    {
        var (c, inv, eq) = Setup();
        inv.Add("knife", 1);
        inv.Add("charm", 1);
        eq.Equip(inv, 0, 1);
        eq.Equip(inv, 1, 1);
        var saved = eq.ToSave();
        Assert.Equal("knife", saved["weapon"]);

        var other = new Equipment(c);
        var problems = other.Restore(new Dictionary<string, string>(saved)
        {
            ["armor"] = "knife",   // wrong slot
            ["tail"] = "charm",     // unknown slot
            ["shield"] = "missing", // unknown item
        });

        Assert.Equal(3, problems.Count);
        Assert.Equal("knife", other[EquipSlot.Weapon]!.Id);
        Assert.Equal("charm", other[EquipSlot.Accessory]!.Id);
        Assert.Null(other[EquipSlot.Armor]);
    }

    // ---- wallet --------------------------------------------------------------------------------

    [Fact]
    public void Wallet_ClampsAndRejectsOverspending()
    {
        var w = new Wallet(100);
        Assert.False(w.TrySpend(101));
        Assert.True(w.TrySpend(40));
        Assert.Equal(60, w.Zeny);
        Assert.False(w.TrySpend(-5));
        Assert.Equal(0, w.Add(-10));

        w.Set(Wallet.Max - 5);
        Assert.Equal(5, w.Add(1000));
        Assert.Equal(Wallet.Max, w.Zeny);
    }

    // ---- shop ----------------------------------------------------------------------------------

    private static ShopDefinition Shop(ItemCatalog c) =>
        ShopDefinition.Parse("""{ "id": "s", "name": "Test Shop", "stock": ["potion", "knife"] }""", c);

    [Fact]
    public void Buy_SpendsZenyAndAddsItems()
    {
        var (c, inv, _) = Setup();
        var wallet = new Wallet(300);

        var r = ShopService.Buy(Shop(c), "potion", 4, c, wallet, inv);

        Assert.True(r.Ok);
        Assert.Equal(200, r.Zeny);
        Assert.Equal(100, wallet.Zeny);
        Assert.Equal(4, inv.CountOf("potion"));
    }

    [Fact]
    public void Buy_IsAllOrNothing()
    {
        var (c, inv, _) = Setup(1, 1);
        var wallet = new Wallet(1000);

        Assert.Equal(ShopOutcome.BagFull, ShopService.Buy(Shop(c), "potion", 11, c, wallet, inv).Outcome);
        Assert.Equal(ShopOutcome.NotEnoughZeny, ShopService.Buy(Shop(c), "potion", 10, c, new Wallet(499), inv).Outcome);
        Assert.Equal(ShopOutcome.NotInStock, ShopService.Buy(Shop(c), "goo", 1, c, wallet, inv).Outcome);
        Assert.Equal(ShopOutcome.InvalidQuantity, ShopService.Buy(Shop(c), "potion", 0, c, wallet, inv).Outcome);
        Assert.Equal(1000, wallet.Zeny);
        Assert.Null(inv[0]);
    }

    [Fact]
    public void MaxAffordable_IsLimitedByZenyAndSpace()
    {
        var (c, inv, _) = Setup(1, 1);
        Assert.Equal(3, ShopService.MaxAffordable("potion", c, new Wallet(170), inv));
        Assert.Equal(10, ShopService.MaxAffordable("potion", c, new Wallet(9999), inv));
    }

    [Fact]
    public void Sell_PaysHalfPriceAndClampsToTheStack()
    {
        var (c, inv, _) = Setup();
        var wallet = new Wallet();
        inv.Add("goo", 3);
        inv.Add("pebble", 1);

        var r = ShopService.Sell(0, 5, c, wallet, inv);
        Assert.True(r.Ok);
        Assert.Equal(3, r.Quantity);
        Assert.Equal(9, wallet.Zeny); // 7 / 2 = 3 each
        Assert.Null(inv[0]);

        Assert.Equal(ShopOutcome.NotSellable, ShopService.Sell(1, 1, c, wallet, inv).Outcome);
        Assert.Equal(ShopOutcome.Empty, ShopService.Sell(0, 1, c, wallet, inv).Outcome);
    }

    [Theory]
    [InlineData("""{ "id": "s", "stock": [] }""")]
    [InlineData("""{ "id": "s", "stock": ["nope"] }""")]
    [InlineData("""{ "id": "s", "stock": ["pebble"] }""")]
    [InlineData("""{ "id": "s", "stock": ["potion", "potion"] }""")]
    [InlineData("""{ "stock": ["potion"] }""")]
    public void Shop_RejectsBadStock(string json) => Assert.Throws<FormatException>(() => ShopDefinition.Parse(json, Catalog()));

    // ---- zeny drops ----------------------------------------------------------------------------

    [Fact]
    public void RollZeny_RespectsChanceAndRange()
    {
        var drop = new ZenyDrop(5, 12, 0.5f);
        Assert.Equal(0, Loot.RollZeny(drop, new FakeRandom([0.6f])));
        Assert.Equal(9, Loot.RollZeny(drop, new FakeRandom([0.1f], [9])));
        Assert.Equal(0, Loot.RollZeny(null, new FakeRandom()));
    }

    [Fact]
    public void Monster_ParsesZenyAndRejectsBadRanges()
    {
        const string head = """{ "id": "m", "sprite": "res://m.json", """;
        var m = MonsterDefinition.Parse(head + """ "zeny": { "min": 2, "max": 6, "chance": 0.8 } }""");
        Assert.Equal(new ZenyDrop(2, 6, 0.8f), m.Zeny);
        Assert.Null(MonsterDefinition.Parse(head + """ "level": 1 }""").Zeny);
        Assert.Throws<FormatException>(() => MonsterDefinition.Parse(head + """ "zeny": { "min": 6, "max": 2 } }"""));
    }

    // ---- dialogue shop command -----------------------------------------------------------------

    [Fact]
    public void ShopCommand_EndsTheSceneWithAShopEvent()
    {
        var cast = CharacterCatalog.Parse("""{ "characters": [ { "id": "oda", "name": "Oda" } ] }""");
        var script = DialogueParser.Parse("""
            { "id": "t", "commands": [
              { "cmd": "say", "speaker": "oda", "text": "Welcome!" },
              { "cmd": "shop", "shop": "village" },
              { "cmd": "say", "speaker": "oda", "text": "never shown" }
            ] }
            """, cast);
        var runner = new DialogueRunner(script, cast, new FlagStore());

        Assert.IsType<LineEvent>(runner.Next());
        Assert.Equal(new ShopEvent("village"), runner.Next());
        Assert.True(runner.IsFinished);
        Assert.IsType<EndEvent>(runner.Next());
        Assert.Equal(["village"], script.ReferencedShops());
    }

    [Fact]
    public void ShopCommand_NeedsAShopId() =>
        Assert.Throws<FormatException>(() => DialogueParser.Parse("""{ "id": "t", "commands": [ { "cmd": "shop" } ] }"""));

    // ---- save v2 -------------------------------------------------------------------------------

    [Fact]
    public void Save_Version1LoadsWithNoZenyOrEquipment()
    {
        const string v1 = """
            { "version": 1, "savedAt": "2026-11-20T12:00:00+00:00", "map": "field01",
              "player": { "name": "Hero", "level": 2, "exp": 3, "statPoints": 0,
                          "baseStats": { "str": 1, "agi": 1, "vit": 1, "int": 1, "dex": 1, "luk": 1 },
                          "hp": 10, "sp": 5, "position": { "x": 1, "y": 0, "z": 1 } },
              "inventory": [], "flags": {} }
            """;
        var data = SaveSerializer.Deserialize(v1);
        Assert.Equal(0, data.Zeny);
        Assert.Empty(data.Equipment!);
    }

    [Fact]
    public void Save_Version2RoundTripsZenyAndEquipment()
    {
        var data = new SaveData(SaveData.CurrentVersion, DateTimeOffset.UnixEpoch, "field01",
            new PlayerSave("Hero", 1, 0, 0, new StatsSave(1, 1, 1, 1, 1, 1), 10, 5, new PositionSave(0, 0, 0)),
            [], new Dictionary<string, bool>(), 1234, new Dictionary<string, string> { ["weapon"] = "knife" });

        var back = SaveSerializer.Deserialize(SaveSerializer.Serialize(data));

        Assert.Equal(1234, back.Zeny);
        Assert.Equal("knife", back.Equipment!["weapon"]);
    }
}
