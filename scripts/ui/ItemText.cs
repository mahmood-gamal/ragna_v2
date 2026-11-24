using System.Text;
using Game.Core.Items;
using Game.Core.Stats;

namespace Game.Ui;

/// <summary>Tooltip and summary text for items, shared by the inventory, equipment and shop windows.</summary>
public static class ItemText
{
    public static string SlotName(EquipSlot slot) => slot switch
    {
        EquipSlot.Weapon => "Weapon",
        EquipSlot.Shield => "Shield",
        EquipSlot.Armor => "Armor",
        EquipSlot.Headgear => "Headgear",
        EquipSlot.Accessory => "Accessory",
        _ => slot.ToString(),
    };

    /// <summary>"ATK +6, ASPD +10%" style list of a bonus's non-zero parts.</summary>
    public static string Bonuses(StatBonus b)
    {
        var parts = new List<string>();
        void Add(string name, float value, string suffix = "")
        {
            if (value != 0) parts.Add($"{name} {(value > 0 ? "+" : "")}{value:0.#}{suffix}");
        }
        Add("ATK", b.Atk);
        Add("DEF", b.Def);
        Add("Max HP", b.MaxHp);
        Add("Max SP", b.MaxSp);
        Add("HIT", b.Hit);
        Add("FLEE", b.Flee);
        Add("CRIT", b.CritChance * 100f, "%");
        Add("ASPD", b.AttackDelayPercent, "%");
        foreach (var stat in BaseStats.All)
            Add(stat.ToString().ToUpperInvariant(), b.Base[stat]);
        return string.Join(", ", parts);
    }

    /// <summary>Full tooltip. <paramref name="level"/> flags a level requirement the player doesn't meet yet.</summary>
    public static string Tooltip(ItemDefinition item, int level, string? actionHint = null, bool showSellPrice = true)
    {
        var sb = new StringBuilder(item.Name);
        if (item.Equip is { } eq)
        {
            sb.Append($"\n{SlotName(eq.Slot)}");
            if (Bonuses(eq.Bonus) is { Length: > 0 } bonuses)
                sb.Append($"\n{bonuses}");
            if (eq.RequiredLevel > 1)
                sb.Append($"\nRequires base level {eq.RequiredLevel}{(level < eq.RequiredLevel ? "  (too low)" : "")}");
        }
        if (item.Description.Length > 0)
            sb.Append($"\n{item.Description}");
        if (showSellPrice)
            sb.Append(item.IsSellable ? $"\nSells for {item.SellPrice:N0} z" : "\nCan't be sold");
        if (actionHint is not null)
            sb.Append($"\n({actionHint})");
        return sb.ToString();
    }

    /// <summary>What double-clicking this item in the bag does.</summary>
    public static string? BagHint(ItemDefinition item) =>
        item.IsEquipment ? "double-click to equip" : item.IsUsable ? "double-click to use" : null;
}
