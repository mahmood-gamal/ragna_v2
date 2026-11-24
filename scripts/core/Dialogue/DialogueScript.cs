namespace Game.Core.Dialogue;

public enum PortraitSlot
{
    FarLeft,
    Left,
    Right,
    FarRight,
}

public enum Expression
{
    Neutral,
    Happy,
    Angry,
    Sad,
    Surprised,
}

public enum PortraitTransition
{
    Slide,
    Fade,
    None,
}

public enum BackgroundMode
{
    /// <summary>The paused game world, dimmed and blurred.</summary>
    World,
    /// <summary>A full-screen image.</summary>
    Image,
}

public abstract record DialogueCommand;

public sealed record EnterCommand(string Character, PortraitSlot Slot, Expression Expression, bool Flip, PortraitTransition Transition) : DialogueCommand;
public sealed record ExitCommand(string Character, PortraitTransition Transition) : DialogueCommand;
public sealed record ExpressionCommand(string Character, Expression Expression) : DialogueCommand;
/// <param name="Speaker">Character id, or null for narration (no name plate).</param>
public sealed record SayCommand(string? Speaker, string Text) : DialogueCommand;
public sealed record ChoiceCommand(IReadOnlyList<ChoiceOption> Options) : DialogueCommand;
public sealed record SetFlagCommand(string Flag, bool Value) : DialogueCommand;
/// <summary>Jumps to <see cref="Goto"/> when the flag equals <see cref="Value"/>, else to <see cref="Else"/> if given, else continues.</summary>
public sealed record IfFlagCommand(string Flag, bool Value, string Goto, string? Else) : DialogueCommand;
public sealed record BackgroundCommand(BackgroundMode Mode, string? Image) : DialogueCommand;
public sealed record WaitCommand(float Seconds) : DialogueCommand;
public sealed record LabelCommand(string Name) : DialogueCommand;
public sealed record GotoCommand(string Label) : DialogueCommand;
public sealed record EndCommand : DialogueCommand;
/// <summary>Ends the scene and opens a shop (data/shops/{Shop}.json).</summary>
public sealed record ShopCommand(string Shop) : DialogueCommand;

/// <param name="Goto">Label to continue at; null continues after the choice.</param>
/// <param name="SetFlag">Flag set to true when picked.</param>
public sealed record ChoiceOption(string Text, string? Goto, string? SetFlag);

/// <summary>A parsed, validated dialogue scene: commands plus a label index.</summary>
public sealed class DialogueScript
{
    public DialogueScript(string id, IReadOnlyList<DialogueCommand> commands)
    {
        Id = id;
        Commands = commands;
        var labels = new Dictionary<string, int>(StringComparer.Ordinal);
        for (int i = 0; i < commands.Count; i++)
        {
            if (commands[i] is LabelCommand l && !labels.TryAdd(l.Name, i))
                throw new FormatException($"Dialogue '{id}': label '{l.Name}' is defined twice.");
        }
        Labels = labels;
    }

    public string Id { get; }
    public IReadOnlyList<DialogueCommand> Commands { get; }
    public IReadOnlyDictionary<string, int> Labels { get; }

    /// <summary>Every label referenced by goto, if_flag and choices.</summary>
    public IEnumerable<string> ReferencedLabels() => Commands.SelectMany(c => c switch
    {
        GotoCommand g => [g.Label],
        IfFlagCommand f => f.Else is null ? [f.Goto] : new[] { f.Goto, f.Else },
        ChoiceCommand ch => ch.Options.Where(o => o.Goto is not null).Select(o => o.Goto!),
        _ => Array.Empty<string>(),
    });

    /// <summary>Every shop id opened by the script.</summary>
    public IEnumerable<string> ReferencedShops() => Commands.OfType<ShopCommand>().Select(s => s.Shop);

    /// <summary>Every character id mentioned by any command.</summary>
    public IEnumerable<string> ReferencedCharacters() => Commands.SelectMany(c => c switch
    {
        EnterCommand e => [e.Character],
        ExitCommand e => [e.Character],
        ExpressionCommand e => [e.Character],
        SayCommand { Speaker: { } s } => [s],
        _ => Array.Empty<string>(),
    });
}
