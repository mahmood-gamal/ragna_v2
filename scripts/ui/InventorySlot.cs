using Game.Core.Items;
using Godot;

namespace Game.Ui;

/// <summary>One inventory cell. Uses Godot's built-in GUI drag and drop.</summary>
public partial class InventorySlot : PanelContainer
{
    private const int CellSize = 40;

    private readonly int _index;
    private readonly InventoryWindow _owner;
    private TextureRect _icon = null!;
    private Label _count = null!;
    private ItemDefinition? _item;

    public InventorySlot(int index, InventoryWindow owner)
    {
        _index = index;
        _owner = owner;
    }

    // Godot needs a parameterless constructor to recreate script instances (e.g. after a hot reload).
    public InventorySlot() : this(0, null!) { }

    public override void _Ready()
    {
        CustomMinimumSize = new Vector2(CellSize, CellSize);
        AddThemeStyleboxOverride("panel", UiTheme.Box(new Color(0.02f, 0.03f, 0.07f, 0.8f), new Color(0.3f, 0.35f, 0.5f), 1, 3, 2));
        _icon = new TextureRect
        {
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            TextureFilter = TextureFilterEnum.Nearest,
            MouseFilter = MouseFilterEnum.Ignore,
        };
        AddChild(_icon);
        _count = new Label
        {
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Bottom,
            MouseFilter = MouseFilterEnum.Ignore,
        };
        _count.AddThemeFontSizeOverride("font_size", 11);
        _count.AddThemeConstantOverride("outline_size", 4);
        AddChild(_count);
    }

    public void Show(ItemDefinition? item, int count)
    {
        _item = item;
        _icon.Texture = item is not null && ResourceLoader.Exists(item.Icon) ? GD.Load<Texture2D>(item.Icon) : null;
        _count.Text = item is not null && count > 1 ? count.ToString() : "";
        TooltipText = item is null ? "" : $"{item.Name}\n{item.Description}" + (item.IsUsable ? "\n(double-click to use)" : "");
    }

    public override void _GuiInput(InputEvent @event)
    {
        if (_item is null || @event is not InputEventMouseButton { Pressed: true } mb)
            return;
        if ((mb.ButtonIndex == MouseButton.Left && mb.DoubleClick) || mb.ButtonIndex == MouseButton.Right)
        {
            _owner.UseSlot(_index);
            AcceptEvent();
        }
    }

    public override Variant _GetDragData(Vector2 atPosition)
    {
        if (_item is null)
            return default;
        SetDragPreview(new TextureRect
        {
            Texture = _icon.Texture,
            Size = new Vector2(CellSize, CellSize),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            TextureFilter = TextureFilterEnum.Nearest,
            Modulate = new Color(1, 1, 1, 0.8f),
        });
        return _index;
    }

    public override bool _CanDropData(Vector2 atPosition, Variant data) => data.VariantType == Variant.Type.Int;

    public override void _DropData(Vector2 atPosition, Variant data) => _owner.MoveSlot(data.AsInt32(), _index);
}
