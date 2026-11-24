using Game.Core.Items;
using Godot;

namespace Game.Ui;

/// <summary>One equipment row: an icon cell, the slot name and the worn item's name.</summary>
public partial class EquipSlotView : PanelContainer
{
    private readonly EquipSlot _slot;
    private readonly EquipmentWindow _owner;
    private TextureRect _icon = null!;
    private Label _name = null!;
    private ItemDefinition? _item;

    public EquipSlotView(EquipSlot slot, EquipmentWindow owner)
    {
        _slot = slot;
        _owner = owner;
    }

    public EquipSlotView() : this(EquipSlot.Weapon, null!) { }

    public override void _Ready()
    {
        AddThemeStyleboxOverride("panel", UiTheme.Box(new Color(0.02f, 0.03f, 0.07f, 0.5f), new Color(0.3f, 0.35f, 0.5f, 0.6f), 1, 3, 3));
        var row = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        row.AddThemeConstantOverride("separation", 8);
        AddChild(row);

        var cell = new PanelContainer { CustomMinimumSize = new Vector2(InventorySlot.CellSize, InventorySlot.CellSize), MouseFilter = MouseFilterEnum.Ignore };
        cell.AddThemeStyleboxOverride("panel", UiTheme.Box(new Color(0.02f, 0.03f, 0.07f, 0.8f), new Color(0.3f, 0.35f, 0.5f), 1, 3, 2));
        _icon = new TextureRect
        {
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            TextureFilter = TextureFilterEnum.Nearest,
            MouseFilter = MouseFilterEnum.Ignore,
        };
        cell.AddChild(_icon);
        row.AddChild(cell);

        var text = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore, Alignment = BoxContainer.AlignmentMode.Center };
        text.AddThemeConstantOverride("separation", 0);
        var slotLabel = new Label { Text = ItemText.SlotName(_slot), Modulate = UiTheme.MutedText, MouseFilter = MouseFilterEnum.Ignore };
        slotLabel.AddThemeFontSizeOverride("font_size", 11);
        text.AddChild(slotLabel);
        _name = new Label { MouseFilter = MouseFilterEnum.Ignore };
        text.AddChild(_name);
        row.AddChild(text);
    }

    public void Show(ItemDefinition? item, int playerLevel)
    {
        _item = item;
        _icon.Texture = item is not null && ResourceLoader.Exists(item.Icon) ? GD.Load<Texture2D>(item.Icon) : null;
        _name.Text = item?.Name ?? "—";
        _name.Modulate = item is null ? UiTheme.MutedText : Colors.White;
        TooltipText = item is null ? "" : ItemText.Tooltip(item, playerLevel, "double-click to take off");
    }

    public override void _GuiInput(InputEvent @event)
    {
        if (_item is null || @event is not InputEventMouseButton { Pressed: true } mb)
            return;
        if ((mb.ButtonIndex == MouseButton.Left && mb.DoubleClick) || mb.ButtonIndex == MouseButton.Right)
        {
            _owner.Unequip(_slot);
            AcceptEvent();
        }
    }

    public override Variant _GetDragData(Vector2 atPosition)
    {
        if (_item is null)
            return default;
        SetDragPreview(InventorySlot.DragPreview(_icon.Texture));
        return InventorySlot.EquipDragPrefix + _slot;
    }

    public override bool _CanDropData(Vector2 atPosition, Variant data) =>
        data.VariantType == Variant.Type.Int && _owner.Accepts(_slot, data.AsInt32());

    public override void _DropData(Vector2 atPosition, Variant data) => _owner.EquipFromBag(data.AsInt32());
}
