namespace Game.Core.Dialogue;

/// <param name="CharactersPerSecond">Typewriter speed; 0 shows lines instantly.</param>
/// <param name="SkipInterval">While Ctrl is held, seconds between auto-advanced lines.</param>
/// <param name="AutoAdvance">If true, lines advance by themselves after <see cref="AutoAdvanceDelay"/> seconds.</param>
public sealed record DialogueSettings(
    float CharactersPerSecond = 45f,
    float SkipInterval = 0.06f,
    bool AutoAdvance = false,
    float AutoAdvanceDelay = 1.5f);
