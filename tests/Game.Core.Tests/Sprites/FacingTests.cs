using Game.Core.Sprites;

namespace Game.Core.Tests.Sprites;

public class FacingTests
{
    [Theory]
    [InlineData(0f, -1f, 0f)]     // north
    [InlineData(-1f, 0f, 90f)]    // west
    [InlineData(0f, 1f, 180f)]    // south
    [InlineData(1f, 0f, -90f)]    // east
    public void YawDegrees_FollowsGodotConvention(float x, float z, float expected) =>
        Assert.Equal(expected, Facing.YawDegrees(x, z), 3);

    [Theory]
    // Camera looking north (yaw 0)
    [InlineData(0f, 0f, SpriteDirection.North)]       // facing away from camera: back view
    [InlineData(180f, 0f, SpriteDirection.South)]     // facing the camera
    [InlineData(90f, 0f, SpriteDirection.West)]       // facing world west = screen left
    [InlineData(-90f, 0f, SpriteDirection.East)]
    [InlineData(135f, 0f, SpriteDirection.SouthWest)]
    [InlineData(45f, 0f, SpriteDirection.NorthWest)]
    [InlineData(-45f, 0f, SpriteDirection.NorthEast)]
    [InlineData(-135f, 0f, SpriteDirection.SouthEast)]
    // Camera rotated: what matters is the angle between them
    [InlineData(90f, 90f, SpriteDirection.North)]
    [InlineData(0f, 90f, SpriteDirection.East)]
    [InlineData(0f, -45f, SpriteDirection.NorthWest)]
    [InlineData(720f, 360f, SpriteDirection.North)]
    public void ToSpriteDirection_UsesAngleRelativeToCamera(float character, float camera, SpriteDirection expected) =>
        Assert.Equal(expected, Facing.ToSpriteDirection(character, camera));

    [Theory]
    [InlineData(20f, SpriteDirection.North)]
    [InlineData(24f, SpriteDirection.NorthWest)]
    [InlineData(-24f, SpriteDirection.NorthEast)]
    public void ToSpriteDirection_SnapsToNearestOf8(float character, SpriteDirection expected) =>
        Assert.Equal(expected, Facing.ToSpriteDirection(character, 0f));
}
