using Godot;

namespace Game.Gameplay.World;

/// <summary>Generates small pixel-art placeholder textures until real art is supplied.</summary>
public static class PlaceholderTextures
{
    public const int TileTexels = 16;

    /// <summary>A 16×16 noisy swatch around <paramref name="baseColor"/>. Deterministic per seed.</summary>
    public static ImageTexture Tile(Color baseColor, int seed)
    {
        var image = Image.CreateEmpty(TileTexels, TileTexels, false, Image.Format.Rgba8);
        var rng = new System.Random(seed);
        for (int y = 0; y < TileTexels; y++)
        {
            for (int x = 0; x < TileTexels; x++)
            {
                float shade = rng.Next(5) switch { 0 => 0.86f, 1 => 0.94f, 4 => 1.08f, _ => 1f };
                var c = new Color(baseColor.R * shade, baseColor.G * shade, baseColor.B * shade, baseColor.A);
                image.SetPixel(x, y, c.Clamp());
            }
        }
        return ImageTexture.CreateFromImage(image);
    }

    /// <summary>A soft radial black spot for blob shadows: opaque center, transparent edge.</summary>
    public static ImageTexture BlobShadow(int size = 64)
    {
        var image = Image.CreateEmpty(size, size, false, Image.Format.Rgba8);
        float r = size / 2f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float d = new Vector2(x + 0.5f - r, y + 0.5f - r).Length() / r;
                float a = Mathf.Clamp(1f - Mathf.SmoothStep(0.45f, 1f, d), 0f, 1f);
                image.SetPixel(x, y, new Color(0, 0, 0, a));
            }
        }
        return ImageTexture.CreateFromImage(image);
    }
}
