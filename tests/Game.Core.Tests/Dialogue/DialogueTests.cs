using Game.Core.Dialogue;
using Game.Core.Session;

namespace Game.Core.Tests.Dialogue;

public class DialogueTests
{
    private static readonly CharacterCatalog Cast = CharacterCatalog.Parse("""
        { "characters": [ { "id": "hero", "name": "Hero" }, { "id": "elder", "name": "Elder Maren" } ] }
        """);

    private static DialogueRunner Run(string commandsJson, FlagStore? flags = null) =>
        new(DialogueParser.Parse($$"""{ "id": "t", "commands": {{commandsJson}} }""", Cast), Cast, flags ?? new FlagStore());

    [Fact]
    public void Catalog_BuildsPortraitPathsByConvention()
    {
        Assert.Equal("Elder Maren", Cast["elder"].Name);
        Assert.Equal("res://assets/portraits/elder/surprised.png", Cast["elder"].PortraitPath(Expression.Surprised));
    }

    [Fact]
    public void Parse_ReadsEveryCommandType()
    {
        var script = DialogueParser.Parse("""
            { "id": "all", "commands": [
              { "cmd": "background", "mode": "image", "image": "res://bg.png" },
              { "cmd": "enter", "character": "elder", "slot": "right", "expression": "happy", "flip": true, "transition": "fade" },
              { "cmd": "expression", "character": "elder", "expression": "sad" },
              { "cmd": "say", "speaker": "elder", "text": "Hi" },
              { "cmd": "say", "text": "Narration" },
              { "cmd": "choice", "options": [ { "text": "A", "goto": "a", "setFlag": "picked_a" }, { "text": "B" } ] },
              { "cmd": "label", "name": "a" },
              { "cmd": "set_flag", "flag": "f", "value": false },
              { "cmd": "if_flag", "flag": "f", "goto": "a", "else": "b" },
              { "cmd": "label", "name": "b" },
              { "cmd": "wait", "seconds": 0.5 },
              { "cmd": "goto", "label": "b" },
              { "cmd": "exit", "character": "elder" },
              { "cmd": "end" }
            ] }
            """, Cast);

        Assert.Equal(14, script.Commands.Count);
        Assert.Equal(new BackgroundCommand(BackgroundMode.Image, "res://bg.png"), script.Commands[0]);
        Assert.Equal(new EnterCommand("elder", PortraitSlot.Right, Expression.Happy, true, PortraitTransition.Fade), script.Commands[1]);
        Assert.Equal(new SayCommand(null, "Narration"), script.Commands[4]);
        Assert.Equal(new SetFlagCommand("f", false), script.Commands[7]);
        Assert.Equal(new IfFlagCommand("f", true, "a", "b"), script.Commands[8]);
        Assert.Equal(new ExitCommand("elder", PortraitTransition.Fade), script.Commands[12]); // default transition
        Assert.Equal(6, script.Labels["a"]);
    }

    [Theory]
    [InlineData("""[]""", "no commands")]
    [InlineData("""[ { "cmd": "dance" } ]""", "Unknown command")]
    [InlineData("""[ { "cmd": "say" } ]""", "Missing \"text\"")]
    [InlineData("""[ { "cmd": "enter", "character": "elder", "slot": "top" } ]""", "Unknown slot")]
    [InlineData("""[ { "cmd": "expression", "character": "elder", "expression": "smug" } ]""", "Unknown expression")]
    [InlineData("""[ { "cmd": "goto", "label": "nowhere" } ]""", "never defined")]
    [InlineData("""[ { "cmd": "label", "name": "x" }, { "cmd": "label", "name": "x" } ]""", "defined twice")]
    [InlineData("""[ { "cmd": "say", "speaker": "ghost", "text": "Boo" } ]""", "unknown character")]
    [InlineData("""[ { "cmd": "choice", "options": [ { "text": "only one" } ] } ]""", "2–3 options")]
    [InlineData("""[ { "cmd": "choice", "options": [ {"text":"1"}, {"text":"2"}, {"text":"3"}, {"text":"4"} ] } ]""", "2–3 options")]
    [InlineData("""[ { "cmd": "background", "mode": "image" } ]""", "needs an \"image\"")]
    [InlineData("""[ { "cmd": "wait", "seconds": -1 } ]""", "wait needs")]
    public void Parse_RejectsBadScripts(string commands, string messagePart)
    {
        var ex = Assert.Throws<FormatException>(() =>
            DialogueParser.Parse($$"""{ "id": "t", "commands": {{commands}} }""", Cast));
        Assert.Contains(messagePart, ex.Message);
    }

    [Fact]
    public void Parse_ErrorNamesTheCommandIndex()
    {
        var ex = Assert.Throws<FormatException>(() => DialogueParser.Parse(
            """{ "id": "t", "commands": [ { "cmd": "end" }, { "cmd": "oops" } ] }""", Cast));
        Assert.Contains("command #1", ex.Message);
    }

    [Fact]
    public void Runner_EmitsPresentationEventsAndTracksStage()
    {
        var r = Run("""
            [
            { "cmd": "enter", "character": "elder", "slot": "right" },
            { "cmd": "enter", "character": "hero", "slot": "left", "expression": "happy" },
            { "cmd": "say", "speaker": "elder", "text": "Welcome." },
            { "cmd": "expression", "character": "elder", "expression": "angry" },
            { "cmd": "exit", "character": "hero" }
        ]
        """);

        Assert.IsType<EnterEvent>(r.Next());
        Assert.IsType<EnterEvent>(r.Next());
        Assert.Equal(Expression.Happy, r.Stage[PortraitSlot.Left].Expression);

        var line = Assert.IsType<LineEvent>(r.Next());
        Assert.Equal(("Elder Maren", PortraitSlot.Right, "Welcome."), (line.Speaker?.Name, line.SpeakerSlot, line.Text));
        Assert.Equal(PortraitSlot.Right, r.ActiveSpeakerSlot);

        var expr = Assert.IsType<ExpressionEvent>(r.Next());
        Assert.Equal(PortraitSlot.Right, expr.Slot);
        Assert.Equal(Expression.Angry, r.Stage[PortraitSlot.Right].Expression);

        Assert.Equal(PortraitSlot.Left, Assert.IsType<ExitEvent>(r.Next()).Slot);
        Assert.False(r.Stage.ContainsKey(PortraitSlot.Left));

        Assert.IsType<EndEvent>(r.Next());
        Assert.True(r.IsFinished);
        Assert.IsType<EndEvent>(r.Next()); // stays finished
    }

    [Fact]
    public void Runner_EnterIntoOccupiedSlotReportsReplacement_AndReEnterMoves()
    {
        var r = Run("""
            [
            { "cmd": "enter", "character": "elder", "slot": "right" },
            { "cmd": "enter", "character": "hero", "slot": "right" },
            { "cmd": "enter", "character": "hero", "slot": "farLeft" }
        ]
        """);
        r.Next();
        Assert.Equal("elder", Assert.IsType<EnterEvent>(r.Next()).Replaced);
        Assert.Null(Assert.IsType<EnterEvent>(r.Next()).Replaced);
        Assert.Equal([PortraitSlot.FarLeft], r.Stage.Keys);
    }

    [Fact]
    public void Runner_SkipsCommandsForCharactersNotOnStage()
    {
        var r = Run("""
            [
            { "cmd": "expression", "character": "elder", "expression": "sad" },
            { "cmd": "exit", "character": "elder" },
            { "cmd": "say", "speaker": "elder", "text": "Off-stage voice." }
        ]
        """);
        var line = Assert.IsType<LineEvent>(r.Next());
        Assert.Null(line.SpeakerSlot);
    }

    [Fact]
    public void Runner_ChoiceSetsFlagAndBranches()
    {
        var flags = new FlagStore();
        var r = Run("""
            [
            { "cmd": "choice", "options": [ { "text": "Yes", "goto": "yes", "setFlag": "agreed" }, { "text": "No", "goto": "no" } ] },
            { "cmd": "label", "name": "yes" },
            { "cmd": "say", "text": "Great!" },
            { "cmd": "end" },
            { "cmd": "label", "name": "no" },
            { "cmd": "say", "text": "Pity." }
        ]
        """, flags);

        var choice = Assert.IsType<ChoiceEvent>(r.Next());
        Assert.Equal(["Yes", "No"], choice.Options);
        Assert.True(r.AwaitingChoice);
        Assert.Throws<InvalidOperationException>(() => r.Next());

        r.Choose(0);
        Assert.True(flags.Get("agreed"));
        Assert.Equal("Great!", Assert.IsType<LineEvent>(r.Next()).Text);
        Assert.IsType<EndEvent>(r.Next());
        Assert.Equal([new HistoryEntry(null, "Yes", true), new HistoryEntry(null, "Great!")], r.History);
    }

    [Fact]
    public void Runner_ChoiceWithoutGotoContinues()
    {
        var r = Run("""
            [
            { "cmd": "choice", "options": [ { "text": "A" }, { "text": "B" } ] },
            { "cmd": "say", "text": "after" }
        ]
        """);
        r.Next();
        r.Choose(1);
        Assert.Equal("after", Assert.IsType<LineEvent>(r.Next()).Text);
        Assert.Throws<InvalidOperationException>(() => r.Choose(0));
    }

    [Theory]
    [InlineData(true, "returning")]
    [InlineData(false, "first time")]
    public void Runner_IfFlagBranches(bool flagValue, string expected)
    {
        var flags = new FlagStore();
        flags.Set("met", flagValue);
        var r = Run("""
            [
            { "cmd": "if_flag", "flag": "met", "goto": "again" },
            { "cmd": "set_flag", "flag": "met" },
            { "cmd": "say", "text": "first time" },
            { "cmd": "end" },
            { "cmd": "label", "name": "again" },
            { "cmd": "say", "text": "returning" }
        ]
        """, flags);

        Assert.Equal(expected, Assert.IsType<LineEvent>(r.Next()).Text);
        Assert.True(flags.Get("met"));
    }

    [Fact]
    public void Runner_IfFlagElseAndValueFalse()
    {
        var r = Run("""
            [
            { "cmd": "if_flag", "flag": "unset", "value": false, "goto": "a", "else": "b" },
            { "cmd": "label", "name": "b" }, { "cmd": "say", "text": "b" }, { "cmd": "end" },
            { "cmd": "label", "name": "a" }, { "cmd": "say", "text": "a" }
        ]
        """);
        Assert.Equal("a", Assert.IsType<LineEvent>(r.Next()).Text);
    }

    [Fact]
    public void Runner_BackgroundAndWaitPassThrough()
    {
        var r = Run("""[ { "cmd": "background", "mode": "world" }, { "cmd": "wait", "seconds": 1.5 } ]""");
        Assert.Equal(new BackgroundEvent(BackgroundMode.World, null), r.Next());
        Assert.Equal(new WaitEvent(1.5f), r.Next());
    }

    [Fact]
    public void Runner_DetectsSilentLoops()
    {
        var r = Run("""[ { "cmd": "label", "name": "x" }, { "cmd": "goto", "label": "x" } ]""");
        Assert.Throws<InvalidOperationException>(() => r.Next());
    }

    [Fact]
    public void Typewriter_RevealsOverTimeAndCompletes()
    {
        var t = new Typewriter(charactersPerSecond: 10f);
        t.Start("abcdefghij");
        t.Advance(0.25f);
        Assert.Equal(2, t.Visible);
        Assert.False(t.IsComplete);
        t.Complete();
        Assert.True(t.IsComplete);
        Assert.Equal(10, t.Visible);
    }

    [Fact]
    public void Typewriter_PausesAfterSentenceEnds()
    {
        var t = new Typewriter(charactersPerSecond: 10f);
        t.Start("Hi. There");
        t.Advance(0.3f); // "Hi."
        Assert.Equal(3, t.Visible);
        t.Advance(0.3f); // the space costs 1 + 6 after a period
        Assert.Equal(3, t.Visible);
        t.Advance(0.5f);
        Assert.Equal(5, t.Visible);
    }

    [Fact]
    public void Typewriter_ZeroSpeedIsInstant()
    {
        var t = new Typewriter(0f);
        t.Start("instant");
        Assert.True(t.IsComplete);
    }
}
