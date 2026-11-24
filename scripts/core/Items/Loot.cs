using Game.Core.Actors;
using Game.Core.Combat;

namespace Game.Core.Items;

public static class Loot
{
    /// <summary>Rolls a zeny drop. Returns 0 when nothing drops.</summary>
    public static int RollZeny(ZenyDrop? drop, IRandomSource rng)
    {
        if (drop is null || drop.Max <= 0 || drop.Chance <= 0f || rng.NextFloat() >= drop.Chance)
            return 0;
        return rng.Range(Math.Max(0, drop.Min), drop.Max);
    }

    /// <summary>Rolls each drop entry independently.</summary>
    public static IReadOnlyList<ItemStack> Roll(IEnumerable<DropEntry> drops, IRandomSource rng)
    {
        var result = new List<ItemStack>();
        foreach (var d in drops)
        {
            if (d.Chance <= 0f || rng.NextFloat() >= d.Chance)
                continue;
            int count = rng.Range(Math.Max(1, d.Min), Math.Max(Math.Max(1, d.Min), d.Max));
            result.Add(new ItemStack(d.Item, count));
        }
        return result;
    }
}

public enum UseOutcome
{
    Used,
    NotUsable,
    Empty,
    Dead,
}

public static class ItemUse
{
    /// <summary>Uses one item from a slot on <paramref name="user"/>. Consumes it even at full HP, like RO.</summary>
    public static UseOutcome UseFromSlot(Inventory inventory, int slot, ItemCatalog catalog, Combatant user)
    {
        if (inventory[slot] is not { } stack)
            return UseOutcome.Empty;
        var item = catalog[stack.ItemId];
        if (!item.IsUsable)
            return UseOutcome.NotUsable;
        if (user.IsDead)
            return UseOutcome.Dead;

        user.Heal(item.Effect.HealHp, item.Effect.HealSp);
        inventory.RemoveAt(slot, 1);
        return UseOutcome.Used;
    }
}
