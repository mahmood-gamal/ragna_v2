using Game.Core.Stats;

namespace Game.Core.Items;

public enum EquipSlot
{
    Weapon,
    Shield,
    Armor,
    Headgear,
    Accessory,
}

public enum EquipOutcome
{
    Equipped,
    Empty,
    NotEquipment,
    LevelTooLow,
}

/// <summary>
/// What the character is wearing, one item per <see cref="EquipSlot"/>. Worn items don't take bag slots.
/// <see cref="TotalBonus"/> goes to the character's <see cref="StatSheet"/> as one bonus source.
/// </summary>
public sealed class Equipment
{
    private readonly Dictionary<EquipSlot, ItemDefinition> _worn = new();
    private readonly ItemCatalog _catalog;

    public Equipment(ItemCatalog catalog) => _catalog = catalog;

    public event Action? Changed;

    public static IReadOnlyList<EquipSlot> Slots { get; } = Enum.GetValues<EquipSlot>();

    public ItemDefinition? this[EquipSlot slot] => _worn.GetValueOrDefault(slot);

    public IEnumerable<(EquipSlot Slot, ItemDefinition Item)> Worn =>
        Slots.Where(_worn.ContainsKey).Select(s => (s, _worn[s]));

    public StatBonus TotalBonus => _worn.Values.Aggregate(StatBonus.None, (sum, item) => sum + item.Equip!.Bonus);

    /// <summary>
    /// Equips the item in a bag slot. Whatever was worn in that equipment slot goes back into the same bag slot,
    /// so a swap never needs free space.
    /// </summary>
    public EquipOutcome Equip(Inventory inventory, int bagSlot, int level)
    {
        if (inventory[bagSlot] is not { } stack)
            return EquipOutcome.Empty;
        var item = _catalog[stack.ItemId];
        if (item.Equip is not { } info)
            return EquipOutcome.NotEquipment;
        if (level < info.RequiredLevel)
            return EquipOutcome.LevelTooLow;

        inventory.RemoveAt(bagSlot, 1);
        if (_worn.TryGetValue(info.Slot, out var previous) && !inventory.TryPlaceAt(bagSlot, previous.Id))
            inventory.Add(previous.Id, 1); // the stack had more than one, so any free slot will do
        _worn[info.Slot] = item;
        Changed?.Invoke();
        return EquipOutcome.Equipped;
    }

    /// <summary>Moves the worn item back to the bag (into <paramref name="bagSlot"/> if given and empty). False if the bag is full.</summary>
    public bool Unequip(EquipSlot slot, Inventory inventory, int? bagSlot = null)
    {
        if (!_worn.TryGetValue(slot, out var item))
            return false;
        bool placed = bagSlot is { } b && inventory.TryPlaceAt(b, item.Id);
        if (!placed && inventory.Add(item.Id, 1) > 0)
            return false;
        _worn.Remove(slot);
        Changed?.Invoke();
        return true;
    }

    public void Clear()
    {
        _worn.Clear();
        Changed?.Invoke();
    }

    /// <summary>Saved as equipment-slot name → item id.</summary>
    public IReadOnlyDictionary<string, string> ToSave() =>
        Worn.ToDictionary(w => w.Slot.ToString().ToLowerInvariant(), w => w.Item.Id);

    /// <summary>Replaces what's worn (loading a save). Unknown items, unknown slots and mismatches are skipped and reported.</summary>
    public IReadOnlyList<string> Restore(IReadOnlyDictionary<string, string> saved)
    {
        _worn.Clear();
        var problems = new List<string>();
        foreach (var (slotName, itemId) in saved)
        {
            if (!Enum.TryParse<EquipSlot>(slotName, ignoreCase: true, out var slot)) { problems.Add($"unknown equipment slot '{slotName}'"); continue; }
            if (!_catalog.TryGet(itemId, out var item)) { problems.Add($"unknown item '{itemId}'"); continue; }
            if (item.Equip?.Slot != slot) { problems.Add($"'{itemId}' can't be worn as {slotName}"); continue; }
            _worn[slot] = item;
        }
        Changed?.Invoke();
        return problems;
    }
}
