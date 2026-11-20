using Game.Core.Combat;

namespace Game.Core.Tests;

/// <summary>Returns scripted values; floats and ints come from separate queues. Falls back to 0 / min when empty.</summary>
internal sealed class FakeRandom(IEnumerable<float>? floats = null, IEnumerable<int>? ints = null) : IRandomSource
{
    private readonly Queue<float> _floats = new(floats ?? []);
    private readonly Queue<int> _ints = new(ints ?? []);

    public float NextFloat() => _floats.Count > 0 ? _floats.Dequeue() : 0f;

    public int Range(int minInclusive, int maxInclusive) =>
        _ints.Count > 0 ? Math.Clamp(_ints.Dequeue(), minInclusive, maxInclusive) : minInclusive;
}
