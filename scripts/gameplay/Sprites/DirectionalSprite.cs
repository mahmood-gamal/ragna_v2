using Game.Core.Sprites;
using Game.Gameplay.Physics;
using Game.Gameplay.Util;
using Godot;

namespace Game.Gameplay.Sprites;

/// <summary>
/// An 8-direction billboard sprite. Each frame it picks the sheet row from the angle between the character's
/// facing and the active camera, and the column from a <see cref="SpriteAnimator"/>.
/// Y-billboard keeps the sprite upright. Alpha-scissor (not blending) keeps it in the opaque pass,
/// so depth sorting against terrain and other sprites is always right.
/// </summary>
public partial class DirectionalSprite : Sprite3D
{
    [Export(PropertyHint.File, "*.json")] public string SheetPath { get; set; } = "";

    /// <summary>
    /// Pulls the sprite this far toward the camera along the view ray. Its position on screen doesn't change,
    /// but feet no longer clip into ramps rising toward the camera.
    /// </summary>
    [Export] public float CameraNudge { get; set; } = 0.45f;

    private SpriteAnimator? _animator;

    /// <summary>World yaw the character faces (degrees, 0 = north, CCW positive). Set by the owner.</summary>
    public float FacingYawDegrees { get; set; } = 180f;

    public SpriteSheetDefinition? Sheet { get; private set; }

    public SpriteAnimator? Animator => _animator;

    /// <summary>The direction shown last frame; useful for debugging and for effects that should face the same way.</summary>
    public SpriteDirection Direction { get; private set; }

    public override void _Ready()
    {
        Billboard = BaseMaterial3D.BillboardModeEnum.FixedY;
        TextureFilter = BaseMaterial3D.TextureFilterEnum.Nearest;
        AlphaCut = AlphaCutMode.Discard;
        Shaded = false;
        DoubleSided = true;
        CastShadow = GeometryInstance3D.ShadowCastingSetting.Off; // the blob shadow stands in for it
        Layers = PhysicsLayers.RenderActors;

        if (!string.IsNullOrEmpty(SheetPath))
            Load(SpriteSheetDefinition.Parse(ResFile.ReadText(SheetPath)));
    }

    public void Load(SpriteSheetDefinition sheet)
    {
        Sheet = sheet;
        Texture = GD.Load<Texture2D>(sheet.Texture);
        Hframes = sheet.Columns;
        Vframes = sheet.Rows;
        PixelSize = sheet.PixelSize;
        Centered = true;
        // Offset is in pixels with +Y up; move the anchor pixel onto the node origin.
        Offset = new Vector2(sheet.FrameWidth / 2f - sheet.AnchorX, sheet.AnchorY - sheet.FrameHeight / 2f);
        _animator = new SpriteAnimator(sheet, sheet.Animations[0].Name);
        Frame = _animator.SheetFrame(SpriteDirection.South);
    }

    public void Play(string animation, bool restart = false)
    {
        if (_animator is not null && Sheet!.HasAnimation(animation))
            _animator.Play(animation, restart);
    }

    public override void _Process(double delta)
    {
        if (_animator is null)
            return;

        _animator.Advance((float)delta);

        var camera = GetViewport().GetCamera3D();
        float cameraYaw = 0f;
        if (camera is not null)
        {
            var forward = -camera.GlobalBasis.Z;
            cameraYaw = Facing.YawDegrees(forward.X, forward.Z);

            var parent = GetParentOrNull<Node3D>();
            var origin = parent?.GlobalPosition ?? GlobalPosition;
            var toCamera = (camera.GlobalPosition - origin).Normalized();
            GlobalPosition = origin + toCamera * CameraNudge;
        }

        Direction = Facing.ToSpriteDirection(FacingYawDegrees, cameraYaw);
        Frame = _animator.SheetFrame(Direction);
    }
}
