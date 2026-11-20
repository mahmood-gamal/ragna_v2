using Game.Gameplay.Physics;
using Godot;

namespace Game.Gameplay.Fx;

/// <summary>
/// A small HP bar that always faces the camera and draws on top of the world.
/// Built from two Sprite3Ds: billboarding happens in the sprite's own plane, so a left-anchored fill
/// (offset + region width) shrinks from the right correctly whatever the camera angle.
/// </summary>
public partial class HpBar3D : Node3D
{
    private const int TexWidth = 64;
    private const int TexHeight = 8;

    [Export] public float Width { get; set; } = 0.8f;

    private static ImageTexture? _white;
    private Sprite3D _back = null!;
    private Sprite3D _fill = null!;
    private float _fraction = 1f;

    public override void _Ready()
    {
        _white ??= ImageTexture.CreateFromImage(SolidImage(TexWidth + 2, TexHeight + 2));
        float pixel = Width / TexWidth;

        _back = MakeSprite(pixel, new Color(0.08f, 0.08f, 0.1f, 0.85f), priority: 10);
        _back.Offset = new Vector2(-(TexWidth + 2) / 2f, -1f);
        _fill = MakeSprite(pixel, Colors.White, priority: 11);
        _fill.RegionEnabled = true;
        _fill.Offset = new Vector2(-TexWidth / 2f, 0f);
        AddChild(_back);
        AddChild(_fill);
        SetFraction(_fraction);
    }

    public void SetFraction(float fraction)
    {
        _fraction = Mathf.Clamp(fraction, 0f, 1f);
        if (_fill is null)
            return;
        _fill.Visible = _fraction > 0f;
        _fill.RegionRect = new Rect2(1, 1, Mathf.Max(1f, TexWidth * _fraction), TexHeight);
        _fill.Modulate = _fraction > 0.5f ? new Color(0.35f, 0.85f, 0.35f)
            : _fraction > 0.25f ? new Color(0.95f, 0.8f, 0.25f)
            : new Color(0.9f, 0.25f, 0.2f);
    }

    private static Sprite3D MakeSprite(float pixel, Color color, int priority) => new()
    {
        Texture = _white,
        PixelSize = pixel,
        Centered = false,
        Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
        NoDepthTest = true,
        Shaded = false,
        RenderPriority = priority,
        Modulate = color,
        CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        Layers = PhysicsLayers.RenderActors,
        TextureFilter = BaseMaterial3D.TextureFilterEnum.Nearest,
    };

    private static Image SolidImage(int w, int h)
    {
        var image = Image.CreateEmpty(w, h, false, Image.Format.Rgba8);
        image.Fill(Colors.White);
        return image;
    }
}
