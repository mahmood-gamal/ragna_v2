using Game.Core.Actors;

namespace Game.Core.Items;

/// <summary>A shop's stock, loaded from data/shops/{id}.json. Prices come from the item catalog.</summary>
public sealed record ShopDefinition(string Id, string Name, IReadOnlyList<string> Stock)
{
    public static ShopDefinition Parse(string json, ItemCatalog catalog)
    {
        var f = DefinitionJson.Deserialize<ShopFile>(json, "Shop");
        if (string.IsNullOrWhiteSpace(f.Id)) throw new FormatException("Shop needs an id.");
        if (f.Stock is not { Count: > 0 } stock) throw new FormatException($"Shop '{f.Id}' has no stock.");
        foreach (var id in stock)
        {
            if (!catalog.TryGet(id, out var item)) throw new FormatException($"Shop '{f.Id}' sells unknown item '{id}'.");
            if (item.Price <= 0) throw new FormatException($"Shop '{f.Id}' sells '{id}', which has no price.");
        }
        if (stock.Distinct().Count() != stock.Count) throw new FormatException($"Shop '{f.Id}' lists an item twice.");
        return new ShopDefinition(f.Id, f.Name ?? f.Id, stock);
    }

    private sealed record ShopFile(string? Id, string? Name, List<string>? Stock);
}

public enum ShopOutcome
{
    Done,
    InvalidQuantity,
    NotInStock,
    NotEnoughZeny,
    BagFull,
    Empty,
    NotSellable,
}

public readonly record struct ShopResult(ShopOutcome Outcome, int Quantity = 0, long Zeny = 0)
{
    public bool Ok => Outcome == ShopOutcome.Done;
}

/// <summary>Buying and selling. Both are all-or-nothing: nothing changes unless the whole deal goes through.</summary>
public static class ShopService
{
    public static long BuyCost(ItemDefinition item, int quantity) => (long)item.Price * quantity;

    /// <summary>The most of <paramref name="itemId"/> that can be bought right now (limited by zeny and bag space).</summary>
    public static int MaxAffordable(string itemId, ItemCatalog catalog, Wallet wallet, Inventory inventory)
    {
        var item = catalog[itemId];
        long byZeny = item.Price > 0 ? wallet.Zeny / item.Price : 0;
        return (int)Math.Min(byZeny, inventory.SpaceFor(itemId));
    }

    public static ShopResult Buy(ShopDefinition shop, string itemId, int quantity, ItemCatalog catalog, Wallet wallet, Inventory inventory)
    {
        if (quantity <= 0) return new(ShopOutcome.InvalidQuantity);
        if (!shop.Stock.Contains(itemId)) return new(ShopOutcome.NotInStock);
        var item = catalog[itemId];
        long cost = BuyCost(item, quantity);
        if (!wallet.CanAfford(cost)) return new(ShopOutcome.NotEnoughZeny, quantity, cost);
        if (inventory.SpaceFor(itemId) < quantity) return new(ShopOutcome.BagFull, quantity, cost);

        inventory.Add(itemId, quantity);
        wallet.TrySpend(cost);
        return new(ShopOutcome.Done, quantity, cost);
    }

    /// <summary>Sells up to <paramref name="quantity"/> from a bag slot (clamped to the stack size).</summary>
    public static ShopResult Sell(int bagSlot, int quantity, ItemCatalog catalog, Wallet wallet, Inventory inventory)
    {
        if (quantity <= 0) return new(ShopOutcome.InvalidQuantity);
        if (inventory[bagSlot] is not { } stack) return new(ShopOutcome.Empty);
        var item = catalog[stack.ItemId];
        if (!item.IsSellable) return new(ShopOutcome.NotSellable);

        int count = Math.Min(quantity, stack.Count);
        long gain = (long)item.SellPrice * count;
        inventory.RemoveAt(bagSlot, count);
        wallet.Add(gain);
        return new(ShopOutcome.Done, count, gain);
    }
}
