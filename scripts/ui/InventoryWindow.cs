using Game.Core.Items;
using Game.Gameplay.Actors;
using Godot;

namespace Game.Ui;

/// <summary>
/// The grid inventory (toggle with I). Drag a slot onto another to move/merge/swap;
/// double-click or right-click a consumable to use it. Hover for the item's name and description.
/// </summary>
public partial class InventoryWindow : PanelContainer
{
    private readonly List<InventorySlot> _slots = [];
    private PlayerCharacter? _player;
    private GridContainer _grid = null!;
    private Label _title = null!;

    public override void _Ready()
    {
        var box = new VBoxContainer();
        box.AddThemeConstantOverride("separation", 6);
        AddChild(box);
        _title = new Label { Text = "Inventory" };
        box.AddChild(_title);
        _grid = new GridContainer();
        _grid.AddThemeConstantOverride("h_separation", 3);
        _grid.AddThemeConstantOverride("v_separation", 3);
        box.AddChild(_grid);
        var hint = new Label { Text = "Drag to move · double-click to use", Modulate = UiTheme.MutedText };
        hint.AddThemeFontSizeOverride("font_size", 11);
        box.AddChild(hint);
    }

    public void Bind(PlayerCharacter player)
    {
        if (_player is not null) _player.Inventory.Changed -= Refresh;
        _player = player;
        var inv = player.Inventory;
        _grid.Columns = inv.Columns;
        foreach (var s in _slots) s.QueueFree();
        _slots.Clear();
        for (int i = 0; i < inv.SlotCount; i++)
        {
            var slot = new InventorySlot(i, this);
            _grid.AddChild(slot);
            _slots.Add(slot);
        }
        inv.Changed += Refresh;
        Refresh();
    }

    public override void _ExitTree()
    {
        if (_player is not null) _player.Inventory.Changed -= Refresh;
    }

    internal void MoveSlot(int from, int to) => _player?.Inventory.Move(from, to);

    internal void UseSlot(int slot) => _player?.UseItem(slot);

    private void Refresh()
    {
        if (_player is null) return;
        var inv = _player.Inventory;
        int used = 0;
        for (int i = 0; i < _slots.Count; i++)
        {
            var stack = inv[i];
            if (stack is not null) used++;
            _slots[i].Show(stack is { } s ? _player.Items[s.ItemId] : null, stack?.Count ?? 0);
        }
        _title.Text = $"Inventory   {used} / {inv.SlotCount}";
    }
}
