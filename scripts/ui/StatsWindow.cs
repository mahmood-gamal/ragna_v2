using Game.Core.Stats;
using Game.Gameplay.Actors;
using Godot;

namespace Game.Ui;

/// <summary>
/// Character window (toggle with C): base stats with "+" buttons for stat points, bonuses from gear in a
/// second color, and derived stats (which already include gear).
/// </summary>
public partial class StatsWindow : PanelContainer
{
    private readonly Dictionary<BaseStat, (Label Value, Label Bonus, Label Cost, Button Plus)> _rows = new();
    private static readonly Color BonusColor = new(0.55f, 0.9f, 0.55f);
    private PlayerCharacter? _player;
    private Label _points = null!;
    private Label _derived = null!;
    private Label _gear = null!;

    public override void _Ready()
    {
        CustomMinimumSize = new Vector2(260, 0);
        var box = new VBoxContainer();
        box.AddThemeConstantOverride("separation", 6);
        AddChild(box);
        box.AddChild(new Label { Text = "Character" });

        var grid = new GridContainer { Columns = 5 };
        grid.AddThemeConstantOverride("h_separation", 10);
        box.AddChild(grid);
        foreach (var stat in BaseStats.All)
        {
            grid.AddChild(new Label { Text = stat.ToString().ToUpperInvariant(), CustomMinimumSize = new Vector2(40, 0) });
            var value = new Label { CustomMinimumSize = new Vector2(28, 0), HorizontalAlignment = HorizontalAlignment.Right };
            grid.AddChild(value);
            var bonus = new Label { Modulate = BonusColor, CustomMinimumSize = new Vector2(26, 0) };
            grid.AddChild(bonus);
            var plus = new Button { Text = "+", CustomMinimumSize = new Vector2(24, 22), FocusMode = FocusModeEnum.None };
            var s = stat;
            plus.Pressed += () => _player?.TryRaiseStat(s);
            grid.AddChild(plus);
            var cost = new Label { Modulate = UiTheme.MutedText };
            cost.AddThemeFontSizeOverride("font_size", 11);
            grid.AddChild(cost);
            _rows[stat] = (value, bonus, cost, plus);
        }

        _points = new Label { Modulate = UiTheme.ExpColor };
        box.AddChild(_points);
        box.AddChild(new HSeparator());
        _derived = new Label();
        _derived.AddThemeFontSizeOverride("font_size", 13);
        box.AddChild(_derived);
        _gear = new Label { Modulate = BonusColor, AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = new Vector2(240, 0) };
        _gear.AddThemeFontSizeOverride("font_size", 11);
        box.AddChild(_gear);
    }

    public void Bind(PlayerCharacter player)
    {
        Unbind();
        _player = player;
        player.Combatant.Stats.Changed += Refresh;
        player.Progression.Changed += Refresh;
        Refresh();
    }

    public override void _ExitTree() => Unbind();

    private void Unbind()
    {
        if (_player is null) return;
        _player.Combatant.Stats.Changed -= Refresh;
        _player.Progression.Changed -= Refresh;
        _player = null;
    }

    private void Refresh()
    {
        if (_player is null) return;
        var stats = _player.Combatant.Stats;
        int points = _player.Progression.StatPoints;
        var gear = _player.Equipment.TotalBonus;
        foreach (var (stat, row) in _rows)
        {
            int value = stats.Base[stat];
            int extra = gear.Base[stat];
            row.Bonus.Text = extra == 0 ? "" : extra > 0 ? $"+{extra}" : extra.ToString();
            int cost = Progression.RaiseCost(value);
            row.Value.Text = value.ToString();
            row.Cost.Text = value >= Progression.MaxBaseStat ? "max" : $"({cost})";
            row.Plus.Disabled = cost > points || value >= Progression.MaxBaseStat;
        }
        _points.Text = $"Stat points: {points}";

        var d = stats.Derived;
        _derived.Text =
            $"ATK  {d.AtkMin}–{d.AtkMax}        DEF  {d.Def}\n" +
            $"HIT  {d.Hit}            FLEE  {d.Flee}\n" +
            $"CRIT {d.CritChance * 100f:0.#}%        ASPD {d.AttacksPerSecond:0.00}/s\n" +
            $"Max HP {d.MaxHp}      Max SP {d.MaxSp}";
        var gearText = ItemText.Bonuses(gear with { Base = default });
        _gear.Text = gearText.Length > 0 ? $"From gear: {gearText}" : "";
    }
}
