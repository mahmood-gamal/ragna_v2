using Game.Core.Items;
using Game.Gameplay.Fx;
using Game.Gameplay.Physics;
using Godot;

namespace Game.Gameplay.Items;

/// <summary>Something the mouse can highlight (shows a name tag while hovered).</summary>
public interface IHoverable
{
    void SetHovered(bool hovered);
}

/// <summary>
/// An item lying on the ground: a bobbing billboard icon that can be clicked to pick up.
/// It's an Area3D on the items layer purely so mouse raycasts can find it; it never monitors overlaps.
/// Disappears after <see cref="Lifetime"/> seconds, blinking for the last few.
/// Its name shows while hovered, or while every drop is revealed (holding Alt); revealed drops are also
/// brightened and enlarged so they stand out from the grass.
/// </summary>
public partial class GroundItem : Area3D, IHoverable
{
    public const float Lifetime = 60f;

    /// <summary>Every ground item joins this group, so "pick up nearby" can find them.</summary>
    public const string Group = "ground_items";

    private const float RevealedScale = 1.35f;
    private const float BlinkTime = 5f;

    private Sprite3D _icon = null!;
    private Label3D _label = null!;
    private float _age;
    private bool _hovered;
    private bool _revealed;
    private float _bobPhase;

    public const string ZenyIcon = "res://assets/items/zeny.png";

    public ItemDefinition Item { get; private set; } = null!;
    /// <summary>Stack size, or the amount for a zeny pile.</summary>
    public int Count { get; private set; }
    /// <summary>A pile of zeny rather than an item; <see cref="Item"/> is only a stand-in for the icon.</summary>
    public bool IsZeny { get; private set; }

    public static GroundItem Create(ItemDefinition item, int count)
    {
        var node = new GroundItem { Item = item, Count = count, Name = $"Drop_{item.Id}" };
        return node;
    }

    public static GroundItem CreateZeny(int amount) => new()
    {
        Item = new ItemDefinition("zeny", "Zeny", ItemType.Etc, "", ZenyIcon, int.MaxValue, new ItemEffect()),
        Count = amount,
        IsZeny = true,
        Name = "Drop_zeny",
    };

    private string LabelText => IsZeny ? $"{Count:N0} Zeny" : Count > 1 ? $"{Item.Name} ×{Count}" : Item.Name;

    public override void _Ready()
    {
        AddToGroup(Group);
        CollisionLayer = PhysicsLayers.Items;
        CollisionMask = 0;
        Monitoring = false;
        Monitorable = false;
        AddChild(new CollisionShape3D { Shape = new SphereShape3D { Radius = 0.35f }, Position = new Vector3(0, 0.3f, 0) });

        _icon = new Sprite3D
        {
            Texture = ResourceLoader.Exists(Item.Icon) ? GD.Load<Texture2D>(Item.Icon) : null,
            PixelSize = 0.017f,
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
            TextureFilter = BaseMaterial3D.TextureFilterEnum.Nearest,
            AlphaCut = SpriteBase3D.AlphaCutMode.Discard,
            Shaded = false,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            Layers = PhysicsLayers.RenderActors,
            Position = new Vector3(0, 0.3f, 0),
        };
        AddChild(_icon);

        _label = new Label3D
        {
            Text = LabelText,
            FontSize = 40,
            PixelSize = 0.006f,
            OutlineSize = 10,
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
            NoDepthTest = true,
            RenderPriority = 15,
            OutlineRenderPriority = 14,
            Layers = PhysicsLayers.RenderActors,
            Position = new Vector3(0, 0.75f, 0),
            Visible = false,
        };
        AddChild(_label);
        AddChild(new BlobShadow { Radius = 0.22f, Opacity = 0.4f });
        UpdateLook();

        _bobPhase = (float)GD.RandRange(0, Mathf.Tau);
        // Pop out of the monster and land.
        _icon.Position = new Vector3(0, 0.9f, 0);
        var tween = CreateTween();
        tween.TweenProperty(_icon, "position:y", 0.3f, 0.35f).SetTrans(Tween.TransitionType.Bounce).SetEase(Tween.EaseType.Out);
    }

    public void SetHovered(bool hovered)
    {
        _hovered = hovered;
        UpdateLook();
    }

    /// <summary>Show the name and highlight this drop (while the "show item names" key is held).</summary>
    public bool Revealed
    {
        get => _revealed;
        set
        {
            _revealed = value;
            if (IsNodeReady()) UpdateLook();
        }
    }

    private void UpdateLook()
    {
        _label.Visible = _hovered || _revealed;
        // Pale gold, so drop names read differently from NPC and monster names.
        _label.Modulate = IsZeny ? new Color(1f, 0.85f, 0.35f) : new Color(1f, 0.95f, 0.75f);
        _icon.Modulate = _hovered ? new Color(1.3f, 1.3f, 1.15f) : _revealed ? new Color(1.2f, 1.2f, 1.1f) : Colors.White;
        _icon.Scale = Vector3.One * (_revealed ? RevealedScale : 1f);
    }

    /// <summary>Some of the stack didn't fit in the inventory; keep the rest on the ground.</summary>
    public void SetRemaining(int count)
    {
        Count = count;
        _label.Text = LabelText;
    }

    public override void _Process(double delta)
    {
        float dt = (float)delta;
        _age += dt;
        if (_age >= Lifetime)
        {
            QueueFree();
            return;
        }
        _bobPhase += dt * 2.5f;
        if (_age > 0.4f)
            _icon.Position = new Vector3(0, 0.3f + Mathf.Sin(_bobPhase) * 0.04f, 0);
        if (_age > Lifetime - BlinkTime)
            _icon.Visible = Mathf.PosMod(_age * 6f, 2f) < 1.4f;
    }
}
