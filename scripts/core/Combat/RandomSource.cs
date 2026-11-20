namespace Game.Core.Combat;

/// <summary>Randomness behind an interface so combat and AI are deterministic in tests.</summary>
public interface IRandomSource
{
    /// <summary>Uniform in [0, 1).</summary>
    float NextFloat();

    /// <summary>Uniform integer in [minInclusive, maxInclusive].</summary>
    int Range(int minInclusive, int maxInclusive);
}

public sealed class SystemRandomSource(int? seed = null) : IRandomSource
{
    private readonly Random _random = seed is { } s ? new Random(s) : new Random();

    public float NextFloat() => _random.NextSingle();

    public int Range(int minInclusive, int maxInclusive) => _random.Next(minInclusive, maxInclusive + 1);
}
