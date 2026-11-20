using System.Diagnostics.CodeAnalysis;
using System.Text.Json;

namespace Game.Core.Items;

public enum ItemType
{
    /// <summary>Used from the inventory (potions, food).</summary>
    Consumable,
    /// <summary>Loot and crafting materials; can't be used.</summary>
    Etc,
    /// <summary>Reserved for equipment (not built yet).</summary>
    Equipment,
}

/// <summary>What using a consumable does. More effect kinds can be added as fields without breaking data.</summary>
public sealed record ItemEffect(int HealHp = 0, int HealSp = 0);

public sealed record ItemDefinition(
    string Id,
    string Name,
    ItemType Type,
    string Description,
    string Icon,
    int MaxStack,
    ItemEffect Effect)
{
    public bool IsUsable => Type == ItemType.Consumable;
}

/// <summary>All item types, loaded from data/items/items.json.</summary>
public sealed class ItemCatalog
{
    private readonly Dictionary<string, ItemDefinition> _items;

    public ItemCatalog(IEnumerable<ItemDefinition> items)
    {
        _items = new Dictionary<string, ItemDefinition>(StringComparer.Ordinal);
        foreach (var item in items)
        {
            if (!_items.TryAdd(item.Id, item))
                throw new FormatException($"Duplicate item id '{item.Id}'.");
        }
    }

    public IReadOnlyCollection<ItemDefinition> All => _items.Values;

    public bool TryGet(string id, [MaybeNullWhen(false)] out ItemDefinition item) => _items.TryGetValue(id, out item);

    public ItemDefinition this[string id] =>
        _items.TryGetValue(id, out var item) ? item : throw new KeyNotFoundException($"Unknown item '{id}'.");

    public static ItemCatalog Parse(string json)
    {
        CatalogFile? file;
        try
        {
            file = JsonSerializer.Deserialize<CatalogFile>(json, JsonDefaults.Options);
        }
        catch (JsonException ex)
        {
            throw new FormatException($"Item catalog JSON is invalid: {ex.Message}", ex);
        }
        if (file?.Items is not { Count: > 0 } entries)
            throw new FormatException("Item catalog has no items.");

        return new ItemCatalog(entries.Select(e =>
        {
            if (string.IsNullOrWhiteSpace(e.Id))
                throw new FormatException("An item has no id.");
            return new ItemDefinition(
                e.Id,
                e.Name ?? e.Id,
                e.Type,
                e.Description ?? "",
                e.Icon ?? "",
                Math.Max(1, e.MaxStack ?? (e.Type == ItemType.Equipment ? 1 : 99)),
                e.Effect ?? new ItemEffect());
        }));
    }

    private sealed record CatalogFile(List<ItemEntry>? Items);

    private sealed record ItemEntry(string? Id, string? Name, ItemType Type, string? Description, string? Icon, int? MaxStack, ItemEffect? Effect);
}
