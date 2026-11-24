namespace Game.Core.Items;

public readonly record struct ItemStack(string ItemId, int Count);

/// <summary>
/// A fixed-size grid of slots (row-major). Adding fills existing stacks first, then empty slots in order.
/// Raises <see cref="Changed"/> after every modification.
/// </summary>
public sealed class Inventory
{
    private readonly ItemStack?[] _slots;
    private readonly ItemCatalog _catalog;

    public Inventory(ItemCatalog catalog, int columns = 6, int rows = 4)
    {
        if (columns < 1 || rows < 1) throw new ArgumentOutOfRangeException(nameof(columns));
        _catalog = catalog;
        Columns = columns;
        Rows = rows;
        _slots = new ItemStack?[columns * rows];
    }

    public event Action? Changed;

    public int Columns { get; }
    public int Rows { get; }
    public int SlotCount => _slots.Length;

    public ItemStack? this[int slot] => _slots[slot];

    public int CountOf(string itemId) => _slots.Where(s => s?.ItemId == itemId).Sum(s => s!.Value.Count);

    /// <summary>How many of <paramref name="itemId"/> could still be added.</summary>
    public int SpaceFor(string itemId)
    {
        int max = _catalog[itemId].MaxStack;
        return _slots.Sum(s => s is null ? max : s.Value.ItemId == itemId ? max - s.Value.Count : 0);
    }

    public bool IsFull => _slots.All(s => s is not null);

    /// <summary>Puts a stack into a specific empty slot. Returns false if the slot is taken.</summary>
    public bool TryPlaceAt(int slot, string itemId, int count = 1)
    {
        if (_slots[slot] is not null || count <= 0)
            return false;
        _slots[slot] = new ItemStack(itemId, Math.Min(count, _catalog[itemId].MaxStack));
        Changed?.Invoke();
        return true;
    }

    /// <summary>Adds as many as fit. Returns how many did NOT fit (0 = all added).</summary>
    public int Add(string itemId, int count)
    {
        if (count <= 0) return 0;
        var item = _catalog[itemId];
        int remaining = count;

        for (int i = 0; i < _slots.Length && remaining > 0; i++)
        {
            if (_slots[i] is { } s && s.ItemId == itemId && s.Count < item.MaxStack)
            {
                int put = Math.Min(remaining, item.MaxStack - s.Count);
                _slots[i] = s with { Count = s.Count + put };
                remaining -= put;
            }
        }
        for (int i = 0; i < _slots.Length && remaining > 0; i++)
        {
            if (_slots[i] is null)
            {
                int put = Math.Min(remaining, item.MaxStack);
                _slots[i] = new ItemStack(itemId, put);
                remaining -= put;
            }
        }

        if (remaining != count)
            Changed?.Invoke();
        return remaining;
    }

    /// <summary>Removes up to <paramref name="count"/> from one slot. Returns how many were removed.</summary>
    public int RemoveAt(int slot, int count = 1)
    {
        if (_slots[slot] is not { } s || count <= 0)
            return 0;
        int taken = Math.Min(count, s.Count);
        _slots[slot] = s.Count - taken > 0 ? s with { Count = s.Count - taken } : null;
        Changed?.Invoke();
        return taken;
    }

    /// <summary>Moves a slot onto another: merges matching stacks (up to max), otherwise swaps.</summary>
    public void Move(int from, int to)
    {
        if (from == to || _slots[from] is not { } source)
            return;

        if (_slots[to] is { } target && target.ItemId == source.ItemId)
        {
            int max = _catalog[source.ItemId].MaxStack;
            int put = Math.Min(source.Count, max - target.Count);
            if (put <= 0)
                return;
            _slots[to] = target with { Count = target.Count + put };
            _slots[from] = source.Count - put > 0 ? source with { Count = source.Count - put } : null;
        }
        else
        {
            (_slots[from], _slots[to]) = (_slots[to], _slots[from]);
        }
        Changed?.Invoke();
    }

    public void Clear()
    {
        Array.Clear(_slots);
        Changed?.Invoke();
    }

    /// <summary>Replaces the contents (loading a save). Unknown items and out-of-range slots are skipped.</summary>
    public IReadOnlyList<string> Restore(IEnumerable<(int Slot, ItemStack Stack)> contents)
    {
        Array.Clear(_slots);
        var problems = new List<string>();
        foreach (var (slot, stack) in contents)
        {
            if (slot < 0 || slot >= _slots.Length) { problems.Add($"slot {slot} out of range"); continue; }
            if (!_catalog.TryGet(stack.ItemId, out var item)) { problems.Add($"unknown item '{stack.ItemId}'"); continue; }
            if (stack.Count <= 0) continue;
            _slots[slot] = stack with { Count = Math.Min(stack.Count, item.MaxStack) };
        }
        Changed?.Invoke();
        return problems;
    }

    public IEnumerable<(int Slot, ItemStack Stack)> Contents()
    {
        for (int i = 0; i < _slots.Length; i++)
            if (_slots[i] is { } s)
                yield return (i, s);
    }
}
