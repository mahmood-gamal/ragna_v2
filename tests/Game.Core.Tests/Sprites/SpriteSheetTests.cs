using Game.Core.Sprites;

namespace Game.Core.Tests.Sprites;

public class SpriteSheetTests
{
    internal static SpriteSheetDefinition Sheet() => SpriteSheetDefinition.Parse("""
        {
          "texture": "res://a.png", "frameWidth": 48, "frameHeight": 64, "anchorX": 24, "anchorY": 60, "pixelSize": 0.025,
          "animations": [
            { "name": "idle", "frames": 4, "fps": 4 },
            { "name": "walk", "frames": 8, "fps": 10 },
            { "name": "attack", "frames": 6, "fps": 12, "loop": false }
          ]
        }
        """);

    [Fact]
    public void Parse_ReadsLayout()
    {
        var s = Sheet();
        Assert.Equal("res://a.png", s.Texture);
        Assert.Equal(8, s.Columns);
        Assert.Equal(24, s.Rows);
        Assert.Equal(24, s.AnchorX);
        Assert.False(s.Animation("attack").Loop);
        Assert.True(s.Animation("IDLE").Loop);
    }

    [Fact]
    public void Parse_AnchorDefaultsToBottomCenter()
    {
        var s = SpriteSheetDefinition.Parse("""
            { "texture": "res://a.png", "frameWidth": 32, "frameHeight": 40, "pixelSize": 0.03,
              "animations": [ { "name": "idle", "frames": 1, "fps": 1 } ] }
            """);
        Assert.Equal(16, s.AnchorX);
        Assert.Equal(39, s.AnchorY);
    }

    [Theory]
    [InlineData("idle", SpriteDirection.South, 0, 0)]
    [InlineData("idle", SpriteDirection.West, 3, 2 * 8 + 3)]
    [InlineData("walk", SpriteDirection.South, 0, 8 * 8)]
    [InlineData("walk", SpriteDirection.SouthEast, 7, 15 * 8 + 7)]
    [InlineData("attack", SpriteDirection.North, 5, 20 * 8 + 5)]
    [InlineData("idle", SpriteDirection.South, 99, 3)] // clamped to the animation's last frame
    public void FrameIndex_FollowsBlockLayout(string anim, SpriteDirection dir, int frame, int expected) =>
        Assert.Equal(expected, Sheet().FrameIndex(anim, dir, frame));

    [Theory]
    [InlineData("""{ "frameWidth": 1, "frameHeight": 1, "pixelSize": 1, "animations": [ { "name": "a", "frames": 1, "fps": 1 } ] }""")]
    [InlineData("""{ "texture": "x", "frameWidth": 0, "frameHeight": 1, "pixelSize": 1, "animations": [ { "name": "a", "frames": 1, "fps": 1 } ] }""")]
    [InlineData("""{ "texture": "x", "frameWidth": 1, "frameHeight": 1, "pixelSize": 0, "animations": [ { "name": "a", "frames": 1, "fps": 1 } ] }""")]
    [InlineData("""{ "texture": "x", "frameWidth": 1, "frameHeight": 1, "pixelSize": 1, "animations": [] }""")]
    [InlineData("""{ "texture": "x", "frameWidth": 1, "frameHeight": 1, "pixelSize": 1, "animations": [ { "name": "a", "frames": 0, "fps": 1 } ] }""")]
    [InlineData("""{ "texture": "x", "frameWidth": 1, "frameHeight": 1, "pixelSize": 1, "animations": [ { "name": "a", "frames": 1, "fps": 1 }, { "name": "A", "frames": 1, "fps": 1 } ] }""")]
    [InlineData("{")]
    public void Parse_RejectsInvalidSheets(string json) =>
        Assert.Throws<FormatException>(() => SpriteSheetDefinition.Parse(json));
}
