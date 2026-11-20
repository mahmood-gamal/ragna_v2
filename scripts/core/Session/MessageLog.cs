namespace Game.Core.Session;

public enum MessageKind
{
    Info,
    Combat,
    Loot,
    Progress,
    System,
}

public readonly record struct LogMessage(string Text, MessageKind Kind);

/// <summary>A bounded, append-only message history for the HUD log.</summary>
public sealed class MessageLog(int capacity = 100)
{
    private readonly Queue<LogMessage> _messages = new();

    public event Action<LogMessage>? Added;

    public int Capacity { get; } = Math.Max(1, capacity);

    public IReadOnlyCollection<LogMessage> Messages => _messages;

    public void Add(string text, MessageKind kind = MessageKind.Info)
    {
        var message = new LogMessage(text, kind);
        _messages.Enqueue(message);
        while (_messages.Count > Capacity)
            _messages.Dequeue();
        Added?.Invoke(message);
    }
}

/// <summary>Named boolean story/dialogue flags. Saved with the game.</summary>
public sealed class FlagStore
{
    private readonly Dictionary<string, bool> _flags = new(StringComparer.Ordinal);

    public event Action<string, bool>? Changed;

    public IReadOnlyDictionary<string, bool> All => _flags;

    /// <summary>Unset flags read as false.</summary>
    public bool Get(string name) => _flags.TryGetValue(name, out bool v) && v;

    public void Set(string name, bool value = true)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Flag name is empty.", nameof(name));
        if (_flags.TryGetValue(name, out bool old) && old == value)
            return;
        _flags[name] = value;
        Changed?.Invoke(name, value);
    }

    public void Restore(IReadOnlyDictionary<string, bool> flags)
    {
        _flags.Clear();
        foreach (var (k, v) in flags)
            _flags[k] = v;
    }
}
