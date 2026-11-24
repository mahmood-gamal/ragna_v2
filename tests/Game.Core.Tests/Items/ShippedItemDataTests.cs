using Game.Core.Actors;
using Game.Core.Dialogue;
using Game.Core.Items;

namespace Game.Core.Tests.Items;

/// <summary>Validates the real item, shop and monster files, and the links between them.</summary>
public class ShippedItemDataTests
{
    private static string DataPath(params string[] parts)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "project.godot")))
            dir = dir.Parent;
        Assert.NotNull(dir);
        return Path.Combine([dir!.FullName, "data", .. parts]);
    }

    private static ItemCatalog Items() => ItemCatalog.Parse(File.ReadAllText(DataPath("items", "items.json")));

    [Fact]
    public void EveryShopParsesAgainstTheCatalog()
    {
        var items = Items();
        var shops = Directory.GetFiles(DataPath("shops"), "*.json");
        Assert.NotEmpty(shops);
        foreach (var file in shops)
        {
            var shop = ShopDefinition.Parse(File.ReadAllText(file), items);
            Assert.Equal(Path.GetFileNameWithoutExtension(file), shop.Id);
        }
    }

    [Fact]
    public void EveryShopCommandPointsAtAShopFile()
    {
        foreach (var file in Directory.GetFiles(DataPath("dialogue"), "*.json").Where(f => !f.EndsWith("characters.json")))
        {
            var script = DialogueParser.Parse(File.ReadAllText(file));
            foreach (var shop in script.ReferencedShops())
                Assert.True(File.Exists(DataPath("shops", shop + ".json")), $"{Path.GetFileName(file)} opens missing shop '{shop}'.");
        }
    }

    [Fact]
    public void EveryMonsterDropIsAKnownItem()
    {
        var items = Items();
        foreach (var file in Directory.GetFiles(DataPath("monsters"), "*.json"))
        {
            var monster = MonsterDefinition.Parse(File.ReadAllText(file));
            foreach (var drop in monster.Drops)
                Assert.True(items.TryGet(drop.Item, out _), $"{monster.Id} drops unknown item '{drop.Item}'.");
        }
    }

    [Fact]
    public void EveryItemHasAnIconFile()
    {
        var root = Directory.GetParent(DataPath())!.FullName;
        foreach (var item in Items().All)
        {
            Assert.StartsWith("res://", item.Icon);
            Assert.True(File.Exists(Path.Combine(root, item.Icon["res://".Length..])), $"{item.Id}: missing icon {item.Icon}");
        }
    }
}
