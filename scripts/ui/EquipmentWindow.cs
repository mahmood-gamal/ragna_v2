using Game.Core.Items;
using Game.Gameplay.Actors;
using Godot;

namespace Game.Ui;

/// <summary>
/// What the player is wearing (toggle with U): one row per equipment slot. Double-click or right-click a row to
/// take the item off; drag gear from the inventory onto it to put it on, or drag a worn item back to a bag cell.
/// </summary>
public partial class EquipmentWindow : PanelContainer
{
    private readonly Dictionary<EquipSlot, EquipSlotView> _rows = new();
    private PlayerCharacter? _player;
    private Label _bonus = null!;

    public override void _Ready()
    {
        CustomMinimumSize = new Vector2(250, 0);
        var box = new VBoxContainer();
        box.AddThemeConstantOverride("separation", 4);
        AddChild(box);
        box.AddChild(new Label { Text = "Equipment" });
        foreach (var slot in Equipment.Slots)
        {
            var row = new EquipSlotView(slot, this);
            box.AddChild(row);
            _rows[slot] = row;
        }
        _bonus = new Label { Modulate = UiTheme.MutedText, AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = new Vector2(230, 0) };
        _bonus.AddThemeFontSizeOverride("font_size", 11);
        box.AddChild(_bonus);
        var hint = new Label { Text = "Double-click to take off · drag gear here", Modulate = UiTheme.MutedText };
        hint.AddThemeFontSizeOverride("font_size", 11);
        box.AddChild(hint);
    }

    public void Bind(PlayerCharacter player)
    {
        Unbind();
        _player = player;
        player.Equipment.Changed += Refresh;
        player.Progression.Changed += Refresh;
        Refresh();
    }

    public override void _ExitTree() => Unbind();

    private void Unbind()
    {
        if (_player is null) return;
        _player.Equipment.Changed -= Refresh;
        _player.Progression.Changed -= Refresh;
        _player = null;
    }

    internal PlayerCharacter? Player => _player;

    internal void Unequip(EquipSlot slot) => _player?.Unequip(slot);

    /// <summary>A bag slot was dropped on an equipment row: equip it if it belongs there.</summary>
    internal void EquipFromBag(int bagSlot) => _player?.EquipFromBag(bagSlot);

    internal bool Accepts(EquipSlot slot, int bagSlot) =>
        _player?.Inventory[bagSlot] is { } stack && _player.Items[stack.ItemId].Equip?.Slot == slot;

    private void Refresh()
    {
        if (_player is null) return;
        foreach (var (slot, row) in _rows)
            row.Show(_player.Equipment[slot], _player.Progression.Level);
        var bonus = ItemText.Bonuses(_player.Equipment.TotalBonus);
        _bonus.Text = bonus.Length > 0 ? $"Total: {bonus}" : "Nothing equipped.";
    }
}
