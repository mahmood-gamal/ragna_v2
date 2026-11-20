namespace Game.Core.Dialogue;

/// <summary>Reveals a line over time at a configurable speed. Punctuation adds a short pause, like a breath.</summary>
public sealed class Typewriter
{
    /// <summary>Extra delay after these characters, in "characters' worth" of time.</summary>
    private const float SentencePause = 6f;
    private const float CommaPause = 2.5f;

    private string _text = "";
    private float _budget;

    public Typewriter(float charactersPerSecond = 45f) => CharactersPerSecond = charactersPerSecond;

    /// <summary>Zero or less reveals instantly.</summary>
    public float CharactersPerSecond { get; set; }

    public int Visible { get; private set; }
    public int Length => _text.Length;
    public bool IsComplete => Visible >= _text.Length;

    public void Start(string text)
    {
        _text = text ?? "";
        Visible = 0;
        _budget = 0f;
        if (CharactersPerSecond <= 0f)
            Complete();
    }

    public void Complete() => Visible = _text.Length;

    public void Advance(float deltaSeconds)
    {
        if (IsComplete)
            return;
        _budget += deltaSeconds * CharactersPerSecond;
        while (Visible < _text.Length)
        {
            float cost = 1f + PauseAfter(Visible - 1);
            if (_budget < cost)
                break;
            _budget -= cost;
            Visible++;
        }
    }

    private float PauseAfter(int index)
    {
        if (index < 0 || index >= _text.Length - 1)
            return 0f;
        char c = _text[index];
        bool nextIsSpace = char.IsWhiteSpace(_text[index + 1]);
        return c switch
        {
            '.' or '!' or '?' when nextIsSpace => SentencePause,
            ',' or ';' or ':' when nextIsSpace => CommaPause,
            '…' => SentencePause,
            _ => 0f,
        };
    }
}
