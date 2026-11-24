using Game.Core.Items;
using Game.Gameplay.Actors;
using Godot;

namespace Game.Ui;

/// <summary>
/// Buy/Sell window opened by a dialogue's <c>shop</c> command. The world is paused while it's open and a
/// full-screen backdrop swallows clicks, so nothing happens behind it. Esc or Close shuts it.
/// Rows are rebuilt whenever the bag or the wallet changes.
/// </summary>
public partial class ShopWindow : Control
{
    private PlayerCharacter? _player;
    private ShopDefinition? _shop;
    private bool _pausedBefore;

    private Label _title = null!;
    private Label _zeny = null!;
    private TabContainer _tabs = null!;
    private VBoxContainer _buyList = null!;
    private VBoxContainer _sellList = null!;

    public bool IsOpen => Visible;

    public override void _Ready()
    {
        // Keeps handling input while the tree is paused.
        ProcessMode = ProcessModeEnum.Always;
        MouseFilter = MouseFilterEnum.Stop;
        Visible = false;

        var backdrop = new ColorRect { Color = new Color(0, 0, 0, 0.35f), MouseFilter = MouseFilterEnum.Stop };
        AddChild(backdrop);
        backdrop.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);

        var center = new CenterContainer { MouseFilter = MouseFilterEnum.Ignore };
        AddChild(center);
        center.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);

        var panel = new PanelContainer { CustomMinimumSize = new Vector2(560, 440) };
        center.AddChild(panel);
        var box = new VBoxContainer();
        box.AddThemeConstantOverride("separation", 8);
        panel.AddChild(box);

        var header = new HBoxContainer();
        _title = new Label { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        _title.AddThemeFontSizeOverride("font_size", 18);
        header.AddChild(_title);
        _zeny = new Label { Modulate = UiTheme.ExpColor };
        header.AddChild(_zeny);
        box.AddChild(header);

        _tabs = new TabContainer { SizeFlagsVertical = SizeFlags.ExpandFill };
        box.AddChild(_tabs);
        _buyList = AddTab("Buy");
        _sellList = AddTab("Sell");

        var footer = new HBoxContainer();
        var hint = new Label { Text = "Sells back at half price · equipped items can't be sold", Modulate = UiTheme.MutedText, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        hint.AddThemeFontSizeOverride("font_size", 11);
        footer.AddChild(hint);
        var close = new Button { Text = "Close", CustomMinimumSize = new Vector2(90, 30), FocusMode = FocusModeEnum.None };
        close.Pressed += Close;
        footer.AddChild(close);
        box.AddChild(footer);
    }

    private VBoxContainer AddTab(string name)
    {
        var scroll = new ScrollContainer { Name = name, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        _tabs.AddChild(scroll);
        var list = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        list.AddThemeConstantOverride("separation", 4);
        scroll.AddChild(list);
        return list;
    }

    public void Open(PlayerCharacter player, ShopDefinition shop)
    {
        if (IsOpen) Close();
        _player = player;
        _shop = shop;
        _title.Text = shop.Name;
        _tabs.CurrentTab = 0;
        player.Inventory.Changed += Rebuild;
        player.Wallet.Changed += Rebuild;
        Rebuild();

        _pausedBefore = GetTree().Paused;
        GetTree().Paused = true;
        Visible = true;
    }

    public void Close()
    {
        if (!IsOpen) return;
        Visible = false;
        if (_player is not null)
        {
            _player.Inventory.Changed -= Rebuild;
            _player.Wallet.Changed -= Rebuild;
        }
        _player = null;
        _shop = null;
        GetTree().Paused = _pausedBefore;
    }

    public override void _ExitTree() => Close();

    public override void _UnhandledInput(InputEvent @event)
    {
        if (!IsOpen) return;
        if (@event.IsActionPressed("ui_cancel"))
            Close();
        GetViewport().SetInputAsHandled(); // the shop owns the keyboard while open
    }

    // ---- Rows ---------------------------------------------------------------------------------------

    private void Rebuild()
    {
        if (_player is null || _shop is null) return;
        _zeny.Text = $"Zeny: {_player.Wallet.Zeny:N0}";
        int level = _player.Progression.Level;

        foreach (var child in _buyList.GetChildren()) child.QueueFree();
        foreach (var id in _shop.Stock)
        {
            var item = _player.Items[id];
            int max = ShopService.MaxAffordable(id, _player.Items, _player.Wallet, _player.Inventory);
            var shop = _shop;
            _buyList.AddChild(Row(item, level, $"{item.Price:N0} z", max, "Buy",
                qty => _player?.Buy(shop, id, qty), detail: ItemText.Tooltip(item, level, showSellPrice: false)));
        }

        foreach (var child in _sellList.GetChildren()) child.QueueFree();
        bool any = false;
        foreach (var (slot, stack) in _player.Inventory.Contents())
        {
            var item = _player.Items[stack.ItemId];
            if (!item.IsSellable) continue;
            any = true;
            int bagSlot = slot;
            _sellList.AddChild(Row(item, level, $"{item.SellPrice:N0} z", stack.Count, "Sell",
                qty => _player?.Sell(bagSlot, qty), count: stack.Count, detail: ItemText.Tooltip(item, level)));
        }
        if (!any)
            _sellList.AddChild(new Label { Text = "Nothing in your bag can be sold.", Modulate = UiTheme.MutedText });
    }

    /// <summary>Icon, name, unit price, a quantity box (1..max) and an action button. Disabled when max is 0.</summary>
    private static Control Row(ItemDefinition item, int level, string price, int max, string action, Action<int> onAction,
        int count = 0, string? detail = null)
    {
        var row = new PanelContainer { TooltipText = detail ?? "" };
        row.AddThemeStyleboxOverride("panel", UiTheme.Box(new Color(0.02f, 0.03f, 0.07f, 0.55f), new Color(0.3f, 0.35f, 0.5f, 0.5f), 1, 3, 4));
        var h = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        h.AddThemeConstantOverride("separation", 8);
        row.AddChild(h);

        h.AddChild(new TextureRect
        {
            Texture = ResourceLoader.Exists(item.Icon) ? GD.Load<Texture2D>(item.Icon) : null,
            CustomMinimumSize = new Vector2(32, 32),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            TextureFilter = TextureFilterEnum.Nearest,
            MouseFilter = MouseFilterEnum.Ignore,
        });

        var text = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore };
        text.AddThemeConstantOverride("separation", 0);
        text.AddChild(new Label { Text = count > 1 ? $"{item.Name} ×{count}" : item.Name, MouseFilter = MouseFilterEnum.Ignore });
        string sub = item.Equip is { } eq
            ? $"{ItemText.SlotName(eq.Slot)}  {ItemText.Bonuses(eq.Bonus)}" + (eq.RequiredLevel > level ? $"  (Lv {eq.RequiredLevel})" : "")
            : item.Description;
        var subLabel = new Label { Text = sub, Modulate = UiTheme.MutedText, MouseFilter = MouseFilterEnum.Ignore, ClipText = true, CustomMinimumSize = new Vector2(220, 0) };
        subLabel.AddThemeFontSizeOverride("font_size", 11);
        text.AddChild(subLabel);
        h.AddChild(text);

        h.AddChild(new Label { Text = price, Modulate = UiTheme.ExpColor, CustomMinimumSize = new Vector2(64, 0), HorizontalAlignment = HorizontalAlignment.Right, MouseFilter = MouseFilterEnum.Ignore });

        var qty = new SpinBox { MinValue = 1, MaxValue = Math.Max(1, max), Value = 1, CustomMinimumSize = new Vector2(80, 0), Editable = max > 0 };
        h.AddChild(qty);
        var button = new Button { Text = action, CustomMinimumSize = new Vector2(64, 28), Disabled = max <= 0, FocusMode = FocusModeEnum.None };
        button.Pressed += () => onAction((int)qty.Value);
        h.AddChild(button);
        return row;
    }
}
