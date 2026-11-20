using Game.Gameplay.Physics;
using Game.Gameplay.World;
using Godot;

namespace Game.Gameplay.Fx;

/// <summary>
/// A soft round shadow under a character. A Decal projects downward, so it hugs ramps and edges;
/// its cull mask only hits the world render layer, so it never darkens the character itself.
/// </summary>
public partial class BlobShadow : Decal
{
    [Export] public float Radius { get; set; } = 0.45f;
    [Export(PropertyHint.Range, "0,1")] public float Opacity { get; set; } = 0.55f;

    public override void _Ready()
    {
        TextureAlbedo = PlaceholderShadow.Texture;
        Size = new Vector3(Radius * 2f, 1.5f, Radius * 2f);
        Position = new Vector3(0f, 0.25f, 0f);
        Modulate = new Color(1f, 1f, 1f, Opacity);
        CullMask = PhysicsLayers.RenderWorld;
        UpperFade = 0.3f;
        LowerFade = 0.3f;
    }
}

/// <summary>Shared shadow texture so every blob reuses one image.</summary>
internal static class PlaceholderShadow
{
    private static ImageTexture? _texture;
    public static ImageTexture Texture => _texture ??= PlaceholderTextures.BlobShadow();
}
