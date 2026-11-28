using Game.Core.Dialogue;
using Game.Core.Session;
using Game.Gameplay.Util;
using Game.Ui;
using Godot;

namespace Game.Dialogue;

/// <summary>
/// Full-screen, Fire Emblem-style dialogue on a CanvasLayer above the world. Pauses the scene tree while
/// open (this node keeps running via ProcessMode.Always). Drives a core <see cref="DialogueRunner"/> and
/// presents its events: portraits in four slots, a text box with a speaker name plate, a typewriter,
/// choices, a backdrop (blurred world or an image) and a history log.
/// Controls: click / Enter completes the line, then advances; hold Ctrl to skip; L opens the log.
/// </summary>
public partial class DialogueScene : CanvasLayer
{
    public const string LogAction = "dialogue_log";
    public const string SkipKey = "Ctrl";

    private enum Phase { Closed, Typing, LineDone, Choosing, Waiting, Closing }

    private static readonly Dictionary<PortraitSlot, float> SlotX = new()
    {
        [PortraitSlot.FarLeft] = 0.13f,
        [PortraitSlot.Left] = 0.31f,
        [PortraitSlot.Right] = 0.69f,
        [PortraitSlot.FarRight] = 0.87f,
    };

    [Signal] public delegate void StartedEventHandler();
    [Signal] public delegate void FinishedEventHandler();
    /// <summary>Raised right after <see cref="SignalName.Finished"/> when the scene ended with a <c>shop</c> command.</summary>
    [Signal] public delegate void ShopRequestedEventHandler(string shopId);

    private readonly Dictionary<PortraitSlot, PortraitView> _portraits = new();
    private CharacterCatalog _cast = null!;
    private FlagStore _flags = null!;
    private DialogueSettings _settings = new();
    private DialogueRunner? _runner;
    private Typewriter _typewriter = new();
    private Phase _phase = Phase.Closed;
    private float _timer;
    private bool _pausedBefore;
    private string? _pendingShop;
    private int _choiceCount;

    /// <summary>Choices 1–9 can be picked with the number keys (top row or keypad).</summary>
    private const int MaxChoiceKeys = 9;

    private Control _root = null!;
    private ColorRect _worldBackdrop = null!;
    private ShaderMaterial _backdropMaterial = null!;
    private TextureRect _imageBackdrop = null!;
    private Control _portraitLayer = null!;
    private PanelContainer _textBox = null!;
    private RichTextLabel _text = null!;
    private PanelContainer _namePlate = null!;
    private Label _name = null!;
    private Label _nextIndicator = null!;
    private VBoxContainer _choices = null!;
    private PanelContainer _logPanel = null!;
    private VBoxContainer _logList = null!;
    private ScrollContainer _logScroll = null!;

    public bool IsPlaying => _phase != Phase.Closed;

    public override void _Ready()
    {
        Layer = 50;
        ProcessMode = ProcessModeEnum.Always; // keeps running while the world is paused
        BuildUi();
        _root.Visible = false;
    }

    public void Configure(CharacterCatalog cast, FlagStore flags, DialogueSettings settings)
    {
        _cast = cast;
        _flags = flags;
        _settings = settings;
        _typewriter = new Typewriter(settings.CharactersPerSecond);
    }

    /// <summary>Loads and starts a dialogue script. Returns false (and logs why) if it can't.</summary>
    public bool Play(string scriptPath)
    {
        if (IsPlaying)
            return false;
        DialogueScript script;
        try
        {
            script = DialogueParser.Parse(ResFile.ReadText(scriptPath), _cast);
        }
        catch (Exception ex) when (ex is FormatException or System.IO.IOException)
        {
            GD.PushError($"Can't play dialogue {scriptPath}: {ex.Message}");
            return false;
        }

        _runner = new DialogueRunner(script, _cast, _flags);
        foreach (var p in _portraits.Values) p.Clear();
        _text.Text = "";
        _namePlate.Visible = false;
        _nextIndicator.Visible = false;
        _choices.Visible = false;
        _logPanel.Visible = false;
        SetBackdrop(BackgroundMode.World, null);

        _pausedBefore = GetTree().Paused;
        GetTree().Paused = true;
        _root.Visible = true;
        _root.Modulate = new Color(1, 1, 1, 0);
        CreateTween().TweenProperty(_root, "modulate:a", 1f, 0.25f);
        _backdropMaterial.SetShaderParameter("strength", 0f);
        CreateTween().TweenProperty(_backdropMaterial, "shader_parameter/strength", 1f, 0.35f);

        EmitSignal(SignalName.Started);
        Advance();
        return true;
    }

    // ---- Event loop -----------------------------------------------------------------------------

    private void Advance()
    {
        if (_runner is null)
            return;
        _nextIndicator.Visible = false;

        while (true)
        {
            switch (_runner.Next())
            {
                case BackgroundEvent b:
                    SetBackdrop(b.Mode, b.Image);
                    continue;
                case EnterEvent e:
                    if (e.Replaced is not null) _portraits[e.Slot].Exit(PortraitTransition.Fade);
                    // Remove the character from any other slot it was in (re-entering moves it).
                    foreach (var (slot, view) in _portraits)
                        if (slot != e.Slot && view.CharacterId == e.Character.Id) view.Exit(PortraitTransition.Fade);
                    var target = _portraits[e.Slot];
                    // Portraits are drawn facing right; right-side slots face left unless the script flips them.
                    bool faceLeft = e.Slot is PortraitSlot.Right or PortraitSlot.FarRight;
                    target.Enter(e.Character, e.Expression, faceLeft ^ e.Flip, e.Transition, RestX(e.Slot));
                    continue;
                case ExitEvent e:
                    _portraits[e.Slot].Exit(e.Transition);
                    continue;
                case ExpressionEvent e:
                    _portraits[e.Slot].SetExpression(e.Expression);
                    continue;
                case LineEvent line:
                    ShowLine(line);
                    return;
                case ChoiceEvent choice:
                    ShowChoices(choice);
                    return;
                case WaitEvent w:
                    _phase = Phase.Waiting;
                    _timer = Skipping ? w.Seconds * 0.15f : w.Seconds;
                    return;
                case EndEvent:
                    Close();
                    return;
                case ShopEvent shop:
                    _pendingShop = shop.Shop;
                    Close();
                    return;
            }
        }
    }

    private void ShowLine(LineEvent line)
    {
        _phase = Phase.Typing;
        _timer = 0f;
        _text.Text = line.Text;
        _typewriter.CharactersPerSecond = _settings.CharactersPerSecond;
        _typewriter.Start(line.Text);
        _text.VisibleCharacters = _typewriter.Visible;

        // Name plate on the speaker's side; none for narration.
        _namePlate.Visible = line.Speaker is not null;
        if (line.Speaker is not null)
        {
            _name.Text = line.Speaker.Name;
            bool right = line.SpeakerSlot is PortraitSlot.Right or PortraitSlot.FarRight;
            _namePlate.ResetSize();
            // Wait a frame so the plate has its new size before lining it up with the box edge.
            Callable.From(() => PlaceNamePlate(right)).CallDeferred();
        }

        foreach (var (slot, view) in _portraits)
        {
            if (view.Occupied)
                view.SetActive(line.SpeakerSlot is null ? line.Speaker is null : slot == line.SpeakerSlot);
        }
    }

    private void ShowChoices(ChoiceEvent choice)
    {
        _phase = Phase.Choosing;
        foreach (var child in _choices.GetChildren()) child.QueueFree();
        _choiceCount = choice.Options.Count;
        for (int i = 0; i < choice.Options.Count; i++)
        {
            int index = i;
            var button = new Button
            {
                Text = (i < MaxChoiceKeys ? $"{i + 1}. " : "") + choice.Options[i],
                CustomMinimumSize = new Vector2(440, 46),
                FocusMode = Control.FocusModeEnum.All,
            };
            button.AddThemeFontSizeOverride("font_size", 20);
            button.Pressed += () => OnChoice(index);
            _choices.AddChild(button);
            if (i == 0) button.CallDeferred(Control.MethodName.GrabFocus);
        }
        _choices.Visible = true;
    }

    private void OnChoice(int index)
    {
        if (_phase != Phase.Choosing || _runner is null)
            return;
        _choices.Visible = false;
        _runner.Choose(index);
        Advance();
    }

    private void Close()
    {
        _phase = Phase.Closing;
        foreach (var view in _portraits.Values)
            if (view.Occupied) view.Exit(PortraitTransition.Fade);
        var tween = CreateTween();
        tween.TweenProperty(_root, "modulate:a", 0f, 0.25f);
        tween.TweenCallback(Callable.From(() =>
        {
            _root.Visible = false;
            _phase = Phase.Closed;
            _runner = null;
            GetTree().Paused = _pausedBefore;
            EmitSignal(SignalName.Finished);
            if (_pendingShop is { } shopId)
            {
                _pendingShop = null;
                EmitSignal(SignalName.ShopRequested, shopId);
            }
        }));
    }

    private bool Skipping => Input.IsKeyPressed(Key.Ctrl) && !_logPanel.Visible;

    public override void _Process(double delta)
    {
        float dt = (float)delta;
        switch (_phase)
        {
            case Phase.Typing:
                _typewriter.Advance(Skipping ? 1000f : dt);
                _text.VisibleCharacters = _typewriter.Visible;
                if (_typewriter.IsComplete)
                {
                    _phase = Phase.LineDone;
                    _timer = 0f;
                }
                break;
            case Phase.LineDone:
                _timer += dt;
                _nextIndicator.Visible = Mathf.PosMod(_timer, 0.8f) < 0.55f;
                if ((Skipping && _timer >= _settings.SkipInterval) || (_settings.AutoAdvance && _timer >= _settings.AutoAdvanceDelay))
                    Advance();
                break;
            case Phase.Waiting:
                _timer -= dt;
                if (_timer <= 0f)
                    Advance();
                break;
        }
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (!IsPlaying)
            return;
        GetViewport().SetInputAsHandled(); // the dialogue owns all input while open

        if (@event.IsActionPressed(LogAction) || (_logPanel.Visible && @event.IsActionPressed("ui_cancel")))
        {
            ToggleLog();
            return;
        }
        if (_logPanel.Visible)
            return;

        if (_phase == Phase.Choosing && ChoiceKey(@event) is { } picked)
        {
            OnChoice(picked);
            return;
        }

        bool confirm = @event.IsActionPressed("ui_accept")
            || @event is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left };
        if (!confirm)
            return;

        if (_phase == Phase.Typing)
        {
            _typewriter.Complete();
            _text.VisibleCharacters = -1;
        }
        else if (_phase == Phase.LineDone)
        {
            Advance();
        }
    }

    /// <summary>The choice index for a pressed 1–9 key (top row or keypad), if it names a shown option.</summary>
    private int? ChoiceKey(InputEvent @event)
    {
        if (@event is not InputEventKey { Pressed: true, Echo: false } key)
            return null;
        int index = key.Keycode switch
        {
            >= Key.Key1 and <= Key.Key9 => (int)(key.Keycode - Key.Key1),
            >= Key.Kp1 and <= Key.Kp9 => (int)(key.Keycode - Key.Kp1),
            _ => -1,
        };
        return index >= 0 && index < Math.Min(_choiceCount, MaxChoiceKeys) ? index : null;
    }

    // ---- Backdrop, log, layout ------------------------------------------------------------------

    private void SetBackdrop(BackgroundMode mode, string? image)
    {
        bool useImage = mode == BackgroundMode.Image && image is not null && ResourceLoader.Exists(image);
        if (mode == BackgroundMode.Image && !useImage)
            GD.PushWarning($"Dialogue background image '{image}' not found; using the world.");
        _imageBackdrop.Texture = useImage ? GD.Load<Texture2D>(image) : null;
        _imageBackdrop.Visible = useImage;
        _worldBackdrop.Visible = !useImage;
    }

    private void ToggleLog()
    {
        _logPanel.Visible = !_logPanel.Visible;
        if (!_logPanel.Visible || _runner is null)
            return;
        foreach (var child in _logList.GetChildren()) child.QueueFree();
        foreach (var entry in _runner.History)
        {
            var label = new RichTextLabel { BbcodeEnabled = false, FitContent = true, ScrollActive = false, MouseFilter = Control.MouseFilterEnum.Ignore };
            label.AddThemeFontSizeOverride("normal_font_size", 16);
            if (entry.IsChoice)
            {
                label.PushColor(UiTheme.ExpColor);
                label.AddText($"▶ {entry.Text}");
                label.Pop();
            }
            else
            {
                if (entry.Speaker is not null)
                {
                    label.PushColor(new Color(0.65f, 0.8f, 1f));
                    label.AddText(entry.Speaker + ":  ");
                    label.Pop();
                }
                label.AddText(entry.Text);
            }
            _logList.AddChild(label);
        }
        // Scroll to the newest line once the list has been laid out.
        Callable.From(() => _logScroll.ScrollVertical = (int)_logScroll.GetVScrollBar().MaxValue).CallDeferred();
    }

    private float RestX(PortraitSlot slot) => _root.Size.X * SlotX[slot] - PortraitView.PortraitWidth / 2f;

    private void LayoutPortraits()
    {
        float bottom = _root.Size.Y - 70f;
        foreach (var (slot, view) in _portraits)
            view.PlaceAt(RestX(slot), bottom);
    }

    private void PlaceNamePlate(bool right)
    {
        _namePlate.Position = new Vector2(right ? _textBox.Position.X + _textBox.Size.X - _namePlate.Size.X - 40f : _textBox.Position.X + 40f,
            _textBox.Position.Y - _namePlate.Size.Y + 6f);
    }

    private void BuildUi()
    {
        _root = new Control { Theme = UiTheme.Get(), MouseFilter = Control.MouseFilterEnum.Ignore };
        AddChild(_root);
        _root.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);

        _backdropMaterial = new ShaderMaterial { Shader = new Shader { Code = BackdropShader } };
        _worldBackdrop = new ColorRect { Material = _backdropMaterial, MouseFilter = Control.MouseFilterEnum.Ignore };
        _root.AddChild(_worldBackdrop);
        _worldBackdrop.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);

        _imageBackdrop = new TextureRect
        {
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered,
            TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            SelfModulate = new Color(0.9f, 0.9f, 0.9f),
            Visible = false,
        };
        _root.AddChild(_imageBackdrop);
        _imageBackdrop.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);

        _portraitLayer = new Control { MouseFilter = Control.MouseFilterEnum.Ignore };
        _root.AddChild(_portraitLayer);
        _portraitLayer.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        foreach (var slot in Enum.GetValues<PortraitSlot>())
        {
            var view = new PortraitView { EntrySide = slot is PortraitSlot.Right or PortraitSlot.FarRight ? 1f : -1f };
            _portraitLayer.AddChild(view);
            _portraits[slot] = view;
        }

        _textBox = new PanelContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        _textBox.AddThemeStyleboxOverride("panel", UiTheme.Box(new Color(0.06f, 0.08f, 0.16f, 0.93f), new Color(0.75f, 0.8f, 0.95f), 2, 8, 18));
        _root.AddChild(_textBox);
        _textBox.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.BottomWide);
        _textBox.OffsetLeft = 40; _textBox.OffsetRight = -40; _textBox.OffsetBottom = -24; _textBox.OffsetTop = -24 - 170;

        _text = new RichTextLabel
        {
            ScrollActive = false,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            VisibleCharactersBehavior = TextServer.VisibleCharactersBehavior.CharsAfterShaping,
        };
        _text.AddThemeFontSizeOverride("normal_font_size", 22);
        _textBox.AddChild(_text);

        _nextIndicator = new Label { Text = "▼", MouseFilter = Control.MouseFilterEnum.Ignore, Visible = false, Modulate = UiTheme.ExpColor };
        _textBox.AddChild(_nextIndicator);
        _nextIndicator.SizeFlagsHorizontal = Control.SizeFlags.ShrinkEnd;
        _nextIndicator.SizeFlagsVertical = Control.SizeFlags.ShrinkEnd;

        _namePlate = new PanelContainer { MouseFilter = Control.MouseFilterEnum.Ignore, Visible = false };
        _namePlate.AddThemeStyleboxOverride("panel", UiTheme.Box(new Color(0.22f, 0.27f, 0.48f, 0.97f), new Color(0.85f, 0.88f, 1f), 2, 6, 8));
        _name = new Label();
        _name.AddThemeFontSizeOverride("font_size", 20);
        _namePlate.AddChild(_name);
        _root.AddChild(_namePlate);

        _choices = new VBoxContainer { Visible = false, Alignment = BoxContainer.AlignmentMode.Center };
        _choices.AddThemeConstantOverride("separation", 10);
        _root.AddChild(_choices);
        _choices.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.Center);
        _choices.GrowHorizontal = Control.GrowDirection.Both;
        _choices.GrowVertical = Control.GrowDirection.Both;
        _choices.OffsetTop -= 60; _choices.OffsetBottom -= 60;

        var hint = new Label
        {
            Text = "Click / Enter: next     Hold Ctrl: skip     L: log",
            Modulate = new Color(1, 1, 1, 0.55f),
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        hint.AddThemeFontSizeOverride("font_size", 13);
        _root.AddChild(hint);
        hint.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.TopRight, Control.LayoutPresetMode.Minsize);
        hint.GrowHorizontal = Control.GrowDirection.Begin;
        hint.OffsetLeft -= 14; hint.OffsetRight -= 14; hint.OffsetTop += 10; hint.OffsetBottom += 10;

        _logPanel = new PanelContainer { Visible = false };
        _logPanel.AddThemeStyleboxOverride("panel", UiTheme.Box(new Color(0.05f, 0.06f, 0.12f, 0.98f), UiTheme.BorderColor, 2, 8, 14));
        _root.AddChild(_logPanel);
        _logPanel.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.Center);
        _logPanel.GrowHorizontal = Control.GrowDirection.Both;
        _logPanel.GrowVertical = Control.GrowDirection.Both;
        _logPanel.CustomMinimumSize = new Vector2(720, 460);
        var logBox = new VBoxContainer();
        _logPanel.AddChild(logBox);
        logBox.AddChild(new Label { Text = "Log   (L or Esc to close)" });
        _logScroll = new ScrollContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        logBox.AddChild(_logScroll);
        _logList = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        _logList.AddThemeConstantOverride("separation", 6);
        _logScroll.AddChild(_logList);

        _root.Resized += LayoutPortraits;
        Callable.From(LayoutPortraits).CallDeferred();
    }

    /// <summary>
    /// Samples the already-rendered world with mipmaps for a cheap blur, then darkens it.
    /// "strength" fades the effect in when a scene opens.
    /// </summary>
    private const string BackdropShader = """
        shader_type canvas_item;
        uniform sampler2D screen_tex : hint_screen_texture, filter_linear_mipmap;
        uniform float blur = 3.0;
        uniform float dim = 0.55;
        uniform float strength : hint_range(0.0, 1.0) = 1.0;
        void fragment() {
            vec3 sharp = textureLod(screen_tex, SCREEN_UV, 0.0).rgb;
            vec3 soft = textureLod(screen_tex, SCREEN_UV, blur * strength).rgb;
            vec3 c = mix(sharp, soft, strength) * (1.0 - dim * strength);
            COLOR = vec4(c, 1.0);
        }
        """;
}
