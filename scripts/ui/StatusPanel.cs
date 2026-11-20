using Game.Gameplay.Actors;
using Godot;

namespace Game.Ui;

/// <summary>Top-left window: name, base level, HP / SP / EXP bars. Updates from core events, never polls.</summary>
public partial class StatusPanel : PanelContainer
{
    private PlayerCharacter? _player;
    private Label _title = null!;
    private (ProgressBar Bar, Label Text) _hp, _sp, _exp;
    private Label _points = null!;

    public override void _Ready()
    {
        CustomMinimumSize = new Vector2(240, 0);
        var box = new VBoxContainer();
        box.AddThemeConstantOverride("separation", 3);
        AddChild(box);

        _title = new Label();
        box.AddChild(_title);
        _hp = AddBar(box, "HP", UiTheme.HpColor);
        _sp = AddBar(box, "SP", UiTheme.SpColor);
        _exp = AddBar(box, "EXP", UiTheme.ExpColor);
        _points = new Label { Visible = false, Modulate = UiTheme.ExpColor };
        _points.AddThemeFontSizeOverride("font_size", 12);
        box.AddChild(_points);
    }

    public void Bind(PlayerCharacter player)
    {
        Unbind();
        _player = player;
        player.Combatant.VitalsChanged += Refresh;
        player.Combatant.Stats.Changed += Refresh;
        player.Progression.Changed += Refresh;
        Refresh();
    }

    public override void _ExitTree() => Unbind();

    private void Unbind()
    {
        if (_player is null) return;
        _player.Combatant.VitalsChanged -= Refresh;
        _player.Combatant.Stats.Changed -= Refresh;
        _player.Progression.Changed -= Refresh;
        _player = null;
    }

    private void Refresh()
    {
        if (_player is null) return;
        var c = _player.Combatant;
        var p = _player.Progression;
        _title.Text = $"{_player.DisplayName}    Base Lv. {p.Level}";
        Set(_hp, c.Hp, c.MaxHp, $"{c.Hp} / {c.MaxHp}");
        Set(_sp, c.Sp, c.MaxSp, $"{c.Sp} / {c.MaxSp}");
        Set(_exp, p.LevelProgress, 1f, p.IsMaxLevel ? "MAX" : $"{p.LevelProgress * 100f:0.0}%");
        _points.Visible = p.StatPoints > 0;
        _points.Text = $"{p.StatPoints} stat points available — press C";
    }

    private static void Set((ProgressBar Bar, Label Text) row, float value, float max, string text)
    {
        row.Bar.MaxValue = Mathf.Max(1f, max);
        row.Bar.Value = value;
        row.Text.Text = text;
    }

    private static (ProgressBar, Label) AddBar(VBoxContainer parent, string name, Color color)
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 6);
        parent.AddChild(row);

        var label = new Label { Text = name, CustomMinimumSize = new Vector2(30, 0) };
        label.AddThemeFontSizeOverride("font_size", 12);
        row.AddChild(label);

        var bar = new ProgressBar { CustomMinimumSize = new Vector2(0, 14), SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ShrinkCenter };
        UiTheme.StyleBar(bar, color);
        row.AddChild(bar);

        var text = new Label
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            MouseFilter = MouseFilterEnum.Ignore,
        };
        text.AddThemeFontSizeOverride("font_size", 11);
        text.AddThemeConstantOverride("outline_size", 4);
        text.SetAnchorsPreset(LayoutPreset.FullRect);
        bar.AddChild(text);
        return (bar, text);
    }
}
