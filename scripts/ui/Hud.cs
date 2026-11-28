using Game.Core.Items;
using Game.Core.Session;
using Game.Gameplay.Actors;
using Godot;

namespace Game.Ui;

/// <summary>
/// The game HUD on its own CanvasLayer, built in code: status (top-left), message log (bottom-left),
/// inventory, equipment and character windows (toggled), the shop window, and a key hint line (bottom-right).
/// The full-screen root ignores the mouse so clicks between panels reach the world.
/// </summary>
public partial class Hud : CanvasLayer
{
    public const string ToggleInventoryAction = "toggle_inventory";
    public const string ToggleStatsAction = "toggle_stats";
    public const string ToggleEquipmentAction = "toggle_equipment";

    private Control _root = null!;
    private StatusPanel _status = null!;
    private MessageLogPanel _log = null!;
    private InventoryWindow _inventory = null!;
    private StatsWindow _stats = null!;
    private EquipmentWindow _equipment = null!;
    private ShopWindow _shop = null!;
    private PlayerCharacter? _player;

    public override void _Ready()
    {
        Layer = 10;
        _root = new Control { Theme = UiTheme.Get(), MouseFilter = Control.MouseFilterEnum.Ignore };
        AddChild(_root);
        _root.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);

        _status = Place(new StatusPanel(), Control.LayoutPreset.TopLeft, new Vector2(10, 10));
        _log = Place(new MessageLogPanel(), Control.LayoutPreset.BottomLeft, new Vector2(10, -10));
        _inventory = Place(new InventoryWindow { Visible = false }, Control.LayoutPreset.TopRight, new Vector2(-10, 10));
        _stats = Place(new StatsWindow { Visible = false }, Control.LayoutPreset.TopLeft, new Vector2(10, 130));
        _equipment = Place(new EquipmentWindow { Visible = false }, Control.LayoutPreset.TopRight, new Vector2(-10, 290));

        var hint = new Label
        {
            Text = "Click: move / attack / pick up    Space: pick up nearby    Alt: item names    Q/E: rotate    Wheel: zoom    I: items    U: equip    C: stats    F5/F9: save/load",
            Modulate = new Color(1, 1, 1, 0.6f),
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        hint.AddThemeFontSizeOverride("font_size", 12);
        hint.AddThemeConstantOverride("outline_size", 4);
        Place(hint, Control.LayoutPreset.BottomRight, new Vector2(-10, -8));

        _shop = new ShopWindow();
        _root.AddChild(_shop);
        _shop.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
    }

    public void Bind(PlayerCharacter player, MessageLog log)
    {
        _status.Bind(player);
        _log.Bind(log);
        _inventory.Bind(player);
        _stats.Bind(player);
        _equipment.Bind(player);
        _player = player;
    }

    public bool ShopOpen => _shop.IsOpen;

    /// <summary>Opens the Buy/Sell window (it pauses the world until closed).</summary>
    public void OpenShop(ShopDefinition shop)
    {
        if (_player is null) return;
        _shop.Open(_player, shop);
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event.IsActionPressed(ToggleInventoryAction))
            _inventory.Visible = !_inventory.Visible;
        else if (@event.IsActionPressed(ToggleStatsAction))
            _stats.Visible = !_stats.Visible;
        else if (@event.IsActionPressed(ToggleEquipmentAction))
            _equipment.Visible = !_equipment.Visible;
        else
            return;
        GetViewport().SetInputAsHandled();
    }

    /// <summary>Adds a control anchored to a screen corner; the offset is from that corner.</summary>
    private T Place<T>(T control, Control.LayoutPreset corner, Vector2 offset) where T : Control
    {
        _root.AddChild(control);
        // Grow away from the anchored corner, so when the content resizes the panel stays on screen.
        control.GrowHorizontal = corner is Control.LayoutPreset.TopRight or Control.LayoutPreset.BottomRight
            ? Control.GrowDirection.Begin : Control.GrowDirection.End;
        control.GrowVertical = corner is Control.LayoutPreset.BottomLeft or Control.LayoutPreset.BottomRight
            ? Control.GrowDirection.Begin : Control.GrowDirection.End;
        // Anchors alone keep the old offsets (0), which collapses the rect onto the corner point;
        // setting offsets too sizes it to its minimum size at that corner.
        control.SetAnchorsAndOffsetsPreset(corner, Control.LayoutPresetMode.Minsize);
        control.OffsetLeft += offset.X;
        control.OffsetRight += offset.X;
        control.OffsetTop += offset.Y;
        control.OffsetBottom += offset.Y;
        return control;
    }
}
