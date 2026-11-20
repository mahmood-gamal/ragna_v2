namespace Game.Core.Sprites;

/// <summary>
/// The 8 sprite facings as seen on screen. South faces the viewer, West faces screen-left.
/// The numeric value is the row offset inside an animation block of the sprite sheet.
/// </summary>
public enum SpriteDirection
{
    South = 0,
    SouthWest = 1,
    West = 2,
    NorthWest = 3,
    North = 4,
    NorthEast = 5,
    East = 6,
    SouthEast = 7,
}

public static class Facing
{
    /// <summary>
    /// World yaw in degrees of a horizontal direction, using Godot's convention: 0° faces north (-Z)
    /// and angles grow counter-clockwise seen from above (90° faces west, -X).
    /// </summary>
    /// <remarks>Result is in (-180, 180].</remarks>
    public static float YawDegrees(float x, float z)
    {
        float degrees = MathF.Atan2(-x, -z) * (180f / MathF.PI);
        return degrees <= -180f ? degrees + 360f : degrees; // atan2(-0, -1) gives -180
    }

    /// <summary>
    /// Picks the sprite row for a character facing <paramref name="characterYawDegrees"/> seen by a camera
    /// looking along <paramref name="cameraYawDegrees"/> (both in the <see cref="YawDegrees"/> convention).
    /// A character facing the same way as the camera shows its back (North).
    /// </summary>
    public static SpriteDirection ToSpriteDirection(float characterYawDegrees, float cameraYawDegrees)
    {
        float relative = characterYawDegrees - cameraYawDegrees;
        float steps = (180f - relative) / 45f;
        int index = (int)MathF.Round(steps, MidpointRounding.AwayFromZero);
        return (SpriteDirection)(((index % 8) + 8) % 8);
    }
}
