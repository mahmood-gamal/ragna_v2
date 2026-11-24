namespace Game.Core.Items;

/// <summary>The character's zeny. Never negative, capped at <see cref="Max"/>.</summary>
public sealed class Wallet
{
    public const int Max = 999_999_999;

    public Wallet(int zeny = 0) => Zeny = Math.Clamp(zeny, 0, Max);

    public event Action? Changed;

    public int Zeny { get; private set; }

    /// <summary>Adds zeny up to the cap. Returns how much was actually added.</summary>
    public int Add(long amount)
    {
        if (amount <= 0) return 0;
        int added = (int)Math.Min(amount, (long)Max - Zeny);
        if (added > 0)
        {
            Zeny += added;
            Changed?.Invoke();
        }
        return added;
    }

    public bool CanAfford(long amount) => amount >= 0 && amount <= Zeny;

    public bool TrySpend(long amount)
    {
        if (!CanAfford(amount)) return false;
        if (amount > 0)
        {
            Zeny -= (int)amount;
            Changed?.Invoke();
        }
        return true;
    }

    public void Set(int zeny)
    {
        Zeny = Math.Clamp(zeny, 0, Max);
        Changed?.Invoke();
    }
}
