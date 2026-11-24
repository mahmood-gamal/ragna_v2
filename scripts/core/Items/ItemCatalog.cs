using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using Game.Core.Stats;

namespace Game.Core.Items;

public enum ItemType
{
    /// <summary>Used from the inventory (potions, food).</summary>
    Consumable,
    /// <summary>Loot and crafting materials; can't be used.</summary>
    Etc,
    /// <summary>Worn in an <see cref="EquipSlot"/>; adds its stat bonus while equipped.</summary>
    Equipment,
}

/// <summary>What using a consumable does. More effect kinds can be added as fields without breaking data.</summary>
public sealed record ItemEffect(int HealHp = 0, int HealSp = 0);

/// <summary>How a piece of equipment is worn and what it adds.</summary>
public sealed record EquipInfo(EquipSlot Slot, int RequiredLevel, StatBonus Bonus);

/// <param name="Price">What a shop charges. Shops buy it back for half; 0 means it can't be sold.</param>
public sealed record ItemDefinition(
    string Id,
    string Name,
    ItemType Type,
    string Description,
    string Icon,
    int MaxStack,
    ItemEffect Effect,
    int Price = 0,
    EquipInfo? Equip = null)
{
    public bool IsUsable => Type == ItemType.Consumable;
    public bool IsEquipment => Equip is not null;
    public bool IsSellable => Price > 0;
    public int SellPrice => Price / 2;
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
            if (e.Price is < 0)
                throw new FormatException($"Item '{e.Id}': price can't be negative.");
            if (e.Type == ItemType.Equipment && e.Equip is null)
                throw new FormatException($"Item '{e.Id}' is equipment but has no \"equip\" block.");
            if (e.Type != ItemType.Equipment && e.Equip is not null)
                throw new FormatException($"Item '{e.Id}' has an \"equip\" block but isn't equipment.");
            return new ItemDefinition(
                e.Id,
                e.Name ?? e.Id,
                e.Type,
                e.Description ?? "",
                e.Icon ?? "",
                Math.Max(1, e.MaxStack ?? (e.Type == ItemType.Equipment ? 1 : 99)),
                e.Effect ?? new ItemEffect(),
                e.Price ?? 0,
                e.Equip?.ToInfo(e.Id));
        }));
    }

    private sealed record CatalogFile(List<ItemEntry>? Items);

    private sealed record ItemEntry(
        string? Id, string? Name, ItemType Type, string? Description, string? Icon, int? MaxStack, ItemEffect? Effect,
        int? Price, EquipEntry? Equip);

    /// <summary>Flat JSON form of an equipment bonus. <c>crit</c> is in percent; <c>aspd</c> is percent faster attacks.</summary>
    private sealed record EquipEntry(
        EquipSlot? Slot, int RequiredLevel = 1,
        int Atk = 0, int Def = 0, int MaxHp = 0, int MaxSp = 0, int Hit = 0, int Flee = 0, float Crit = 0f, float Aspd = 0f,
        int Str = 0, int Agi = 0, int Vit = 0, int Int = 0, int Dex = 0, int Luk = 0)
    {
        public EquipInfo ToInfo(string id)
        {
            if (Slot is not { } slot)
                throw new FormatException($"Item '{id}': equip needs a slot (weapon, shield, armor, headgear, accessory).");
            return new EquipInfo(slot, Math.Max(1, RequiredLevel), new StatBonus(
                new BaseStats(Str, Agi, Vit, Int, Dex, Luk), MaxHp, MaxSp, Atk, Def, Hit, Flee, Crit / 100f, Aspd));
        }
    }
}
