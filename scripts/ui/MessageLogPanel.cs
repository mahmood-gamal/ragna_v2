using Game.Core.Session;
using Godot;

namespace Game.Ui;

/// <summary>Bottom-left chat-style log. Ignores the mouse so it never blocks clicks on the world.</summary>
public partial class MessageLogPanel : PanelContainer
{
    private const int VisibleLines = 7;

    private RichTextLabel _text = null!;
    private MessageLog? _log;

    public override void _Ready()
    {
        CustomMinimumSize = new Vector2(420, 150);
        MouseFilter = MouseFilterEnum.Ignore;
        AddThemeStyleboxOverride("panel", UiTheme.Box(new Color(0.03f, 0.04f, 0.08f, 0.55f), new Color(0, 0, 0, 0), 0, 4, 8));

        _text = new RichTextLabel
        {
            BbcodeEnabled = true,
            ScrollFollowing = true,
            FitContent = false,
            MouseFilter = MouseFilterEnum.Ignore,
            SizeFlagsVertical = SizeFlags.ExpandFill,
            ScrollActive = false,
        };
        _text.AddThemeFontSizeOverride("normal_font_size", 13);
        AddChild(_text);
    }

    public void Bind(MessageLog log)
    {
        if (_log is not null) _log.Added -= OnAdded;
        _log = log;
        log.Added += OnAdded;
        Redraw();
    }

    public override void _ExitTree()
    {
        if (_log is not null) _log.Added -= OnAdded;
    }

    private void OnAdded(LogMessage _) => Redraw();

    private void Redraw()
    {
        if (_log is null) return;
        _text.Clear();
        foreach (var m in _log.Messages.TakeLast(VisibleLines))
        {
            _text.PushColor(ColorFor(m.Kind));
            _text.AddText(m.Text);
            _text.Pop();
            _text.Newline();
        }
    }

    private static Color ColorFor(MessageKind kind) => kind switch
    {
        MessageKind.Combat => new Color(1f, 0.6f, 0.55f),
        MessageKind.Loot => new Color(0.6f, 0.95f, 0.65f),
        MessageKind.Progress => UiTheme.ExpColor,
        MessageKind.System => new Color(0.65f, 0.8f, 1f),
        _ => UiTheme.TextColor,
    };
}
