using System.Text.Json;

namespace Game.Core.Sprites;

public sealed record SpriteAnimationDefinition(string Name, int Frames, float Fps, bool Loop = true);

/// <summary>
/// Describes an 8-direction sprite sheet. Layout: each animation is a block of 8 rows (one per
/// <see cref="SpriteDirection"/>, in enum order), stacked top to bottom in the order listed; frames run left to right.
/// The sheet is <see cref="Columns"/> frames wide (the longest animation) and 8 × animations rows tall.
/// The anchor is the pixel (from the frame's top-left) that sits on the ground at the character's position.
/// </summary>
public sealed class SpriteSheetDefinition
{
    public const int DirectionCount = 8;

    private readonly Dictionary<string, int> _animationIndex;

    public SpriteSheetDefinition(
        string texture, int frameWidth, int frameHeight, int anchorX, int anchorY, float pixelSize,
        IReadOnlyList<SpriteAnimationDefinition> animations)
    {
        if (frameWidth <= 0 || frameHeight <= 0)
            throw new FormatException("Sprite frame size must be positive.");
        if (pixelSize <= 0)
            throw new FormatException("Sprite pixelSize must be positive.");
        if (animations.Count == 0)
            throw new FormatException("Sprite sheet needs at least one animation.");

        _animationIndex = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < animations.Count; i++)
        {
            var a = animations[i];
            if (string.IsNullOrWhiteSpace(a.Name) || a.Frames <= 0 || a.Fps <= 0)
                throw new FormatException($"Animation #{i} needs a name, frames > 0 and fps > 0.");
            if (!_animationIndex.TryAdd(a.Name, i))
                throw new FormatException($"Duplicate animation '{a.Name}'.");
        }

        Texture = texture;
        FrameWidth = frameWidth;
        FrameHeight = frameHeight;
        AnchorX = anchorX;
        AnchorY = anchorY;
        PixelSize = pixelSize;
        Animations = animations;
        Columns = animations.Max(a => a.Frames);
    }

    public string Texture { get; }
    public int FrameWidth { get; }
    public int FrameHeight { get; }
    public int AnchorX { get; }
    public int AnchorY { get; }
    public float PixelSize { get; }
    public IReadOnlyList<SpriteAnimationDefinition> Animations { get; }
    public int Columns { get; }
    public int Rows => Animations.Count * DirectionCount;

    public bool HasAnimation(string name) => _animationIndex.ContainsKey(name);

    public SpriteAnimationDefinition Animation(string name) =>
        _animationIndex.TryGetValue(name, out int i) ? Animations[i] : throw new KeyNotFoundException($"No animation '{name}'.");

    /// <summary>Index of a frame in the sheet, counting row by row from the top-left (Sprite3D.Frame).</summary>
    public int FrameIndex(string animation, SpriteDirection direction, int frame)
    {
        if (!_animationIndex.TryGetValue(animation, out int a))
            throw new KeyNotFoundException($"No animation '{animation}'.");
        int f = Math.Clamp(frame, 0, Animations[a].Frames - 1);
        int row = a * DirectionCount + (int)direction;
        return row * Columns + f;
    }

    public static SpriteSheetDefinition Parse(string json)
    {
        SheetFile? file;
        try
        {
            file = JsonSerializer.Deserialize<SheetFile>(json, JsonDefaults.Options);
        }
        catch (JsonException ex)
        {
            throw new FormatException($"Sprite sheet JSON is invalid: {ex.Message}", ex);
        }
        if (file is null || string.IsNullOrWhiteSpace(file.Texture))
            throw new FormatException("Sprite sheet needs a texture.");

        return new SpriteSheetDefinition(
            file.Texture, file.FrameWidth, file.FrameHeight,
            file.AnchorX ?? file.FrameWidth / 2, file.AnchorY ?? file.FrameHeight - 1,
            file.PixelSize, file.Animations ?? []);
    }

    private sealed record SheetFile(
        string? Texture, int FrameWidth, int FrameHeight, int? AnchorX, int? AnchorY, float PixelSize,
        List<SpriteAnimationDefinition>? Animations);
}
