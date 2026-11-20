using Game.Core.Config;

namespace Game.Core.Tests.Config;

public class GameSettingsTests
{
    [Fact]
    public void Parse_ReadsCameraAndMovement()
    {
        var s = GameSettings.Parse("""
            {
              // comments allowed
              "camera": { "pitchDegrees": 40, "minDistance": 5, "maxDistance": 30, "defaultDistance": 12 },
              "movement": { "moveSpeed": 6.5 }
            }
            """);

        Assert.Equal(40f, s.Camera.PitchDegrees);
        Assert.Equal(5f, s.Camera.MinDistance);
        Assert.Equal(12f, s.Camera.DefaultDistance);
        Assert.Equal(30f, s.Camera.FovDegrees); // default kept
        Assert.Equal(6.5f, s.Movement.MoveSpeed);
    }

    [Fact]
    public void Parse_EmptyObject_UsesDefaults() =>
        Assert.Equal(GameSettings.Default, GameSettings.Parse("{}"));

    [Theory]
    [InlineData("""{ "camera": { "minDistance": 40, "maxDistance": 10 } }""")]
    [InlineData("""{ "camera": { "fovDegrees": 0 } }""")]
    [InlineData("""{ "movement": { "moveSpeed": 0 } }""")]
    [InlineData("{ nope")]
    public void Parse_RejectsInvalidValues(string json) =>
        Assert.Throws<FormatException>(() => GameSettings.Parse(json));
}
