using Game.Core.Session;

namespace Game.Core.Dialogue;

/// <summary>Something the presenter shows. Logic commands (flags, labels, jumps) never surface as events.</summary>
public abstract record DialogueEvent;

/// <param name="Replaced">Character that was in the slot before and leaves because of this entrance.</param>
public sealed record EnterEvent(DialogueCharacter Character, PortraitSlot Slot, Expression Expression, bool Flip,
    PortraitTransition Transition, string? Replaced) : DialogueEvent;
public sealed record ExitEvent(DialogueCharacter Character, PortraitSlot Slot, PortraitTransition Transition) : DialogueEvent;
public sealed record ExpressionEvent(DialogueCharacter Character, PortraitSlot Slot, Expression Expression) : DialogueEvent;
/// <param name="Speaker">Null for narration.</param>
/// <param name="SpeakerSlot">Where the speaker stands, or null if not on stage.</param>
public sealed record LineEvent(DialogueCharacter? Speaker, PortraitSlot? SpeakerSlot, string Text) : DialogueEvent;
public sealed record ChoiceEvent(IReadOnlyList<string> Options) : DialogueEvent;
public sealed record BackgroundEvent(BackgroundMode Mode, string? Image) : DialogueEvent;
public sealed record WaitEvent(float Seconds) : DialogueEvent;
public sealed record EndEvent : DialogueEvent;
/// <summary>The scene is over; the presenter closes it and opens this shop. <see cref="DialogueRunner.Next"/> returns <see cref="EndEvent"/> afterwards.</summary>
public sealed record ShopEvent(string Shop) : DialogueEvent;

public sealed record StageActor(string CharacterId, Expression Expression, bool Flip);

public readonly record struct HistoryEntry(string? Speaker, string Text, bool IsChoice = false);

/// <summary>
/// Steps through a <see cref="DialogueScript"/>. Call <see cref="Next"/> whenever the presenter is ready for
/// the next thing to show; after a <see cref="ChoiceEvent"/>, call <see cref="Choose"/> first.
/// Tracks who is on stage, the scene's history (for the log), and reads/writes story flags.
/// </summary>
public sealed class DialogueRunner
{
    /// <summary>Guards against goto loops in data that never reach a presentable command.</summary>
    private const int MaxSilentSteps = 10_000;

    private readonly DialogueScript _script;
    private readonly CharacterCatalog _characters;
    private readonly FlagStore _flags;
    private readonly Dictionary<PortraitSlot, StageActor> _stage = new();
    private readonly List<HistoryEntry> _history = [];
    private ChoiceCommand? _pendingChoice;
    private int _pc;

    public DialogueRunner(DialogueScript script, CharacterCatalog characters, FlagStore flags)
    {
        _script = script;
        _characters = characters;
        _flags = flags;
    }

    public bool IsFinished { get; private set; }
    public bool AwaitingChoice => _pendingChoice is not null;
    public IReadOnlyDictionary<PortraitSlot, StageActor> Stage => _stage;
    public IReadOnlyList<HistoryEntry> History => _history;
    public PortraitSlot? ActiveSpeakerSlot { get; private set; }

    public DialogueEvent Next()
    {
        if (_pendingChoice is not null)
            throw new InvalidOperationException("A choice is pending; call Choose first.");

        for (int steps = 0; steps < MaxSilentSteps; steps++)
        {
            if (IsFinished || _pc >= _script.Commands.Count)
                return Finish();

            var command = _script.Commands[_pc++];
            switch (command)
            {
                case LabelCommand:
                    continue;
                case GotoCommand g:
                    Jump(g.Label);
                    continue;
                case SetFlagCommand f:
                    _flags.Set(f.Flag, f.Value);
                    continue;
                case IfFlagCommand f:
                    if (_flags.Get(f.Flag) == f.Value) Jump(f.Goto);
                    else if (f.Else is not null) Jump(f.Else);
                    continue;
                case EndCommand:
                    return Finish();
                case ShopCommand shop:
                    Finish();
                    return new ShopEvent(shop.Shop);

                case EnterCommand e:
                    return Enter(e);
                case ExitCommand e:
                    if (SlotOf(e.Character) is not { } exitSlot)
                        continue; // not on stage: nothing to show
                    _stage.Remove(exitSlot);
                    if (ActiveSpeakerSlot == exitSlot) ActiveSpeakerSlot = null;
                    return new ExitEvent(_characters[e.Character], exitSlot, e.Transition);
                case ExpressionCommand e:
                    if (SlotOf(e.Character) is not { } exprSlot)
                        continue;
                    _stage[exprSlot] = _stage[exprSlot] with { Expression = e.Expression };
                    return new ExpressionEvent(_characters[e.Character], exprSlot, e.Expression);
                case SayCommand s:
                    var speaker = s.Speaker is null ? null : _characters[s.Speaker];
                    ActiveSpeakerSlot = s.Speaker is null ? null : SlotOf(s.Speaker);
                    _history.Add(new HistoryEntry(speaker?.Name, s.Text));
                    return new LineEvent(speaker, ActiveSpeakerSlot, s.Text);
                case ChoiceCommand c:
                    _pendingChoice = c;
                    return new ChoiceEvent(c.Options.Select(o => o.Text).ToList());
                case BackgroundCommand b:
                    return new BackgroundEvent(b.Mode, b.Image);
                case WaitCommand w:
                    return new WaitEvent(w.Seconds);
                default:
                    throw new InvalidOperationException($"Unhandled command {command.GetType().Name}.");
            }
        }
        throw new InvalidOperationException($"Dialogue '{_script.Id}' looped without showing anything.");
    }

    public void Choose(int index)
    {
        if (_pendingChoice is not { } choice)
            throw new InvalidOperationException("No choice is pending.");
        if (index < 0 || index >= choice.Options.Count)
            throw new ArgumentOutOfRangeException(nameof(index));

        var option = choice.Options[index];
        _pendingChoice = null;
        _history.Add(new HistoryEntry(null, option.Text, IsChoice: true));
        if (option.SetFlag is not null)
            _flags.Set(option.SetFlag);
        if (option.Goto is not null)
            Jump(option.Goto);
    }

    private EnterEvent Enter(EnterCommand e)
    {
        // A character entering again moves to the new slot.
        if (SlotOf(e.Character) is { } current)
            _stage.Remove(current);
        string? replaced = _stage.TryGetValue(e.Slot, out var occupant) ? occupant.CharacterId : null;
        _stage[e.Slot] = new StageActor(e.Character, e.Expression, e.Flip);
        return new EnterEvent(_characters[e.Character], e.Slot, e.Expression, e.Flip, e.Transition, replaced);
    }

    private PortraitSlot? SlotOf(string character)
    {
        foreach (var (slot, actor) in _stage)
            if (actor.CharacterId == character)
                return slot;
        return null;
    }

    private void Jump(string label) => _pc = _script.Labels[label] + 1;

    private EndEvent Finish()
    {
        IsFinished = true;
        _pc = _script.Commands.Count;
        return new EndEvent();
    }
}
