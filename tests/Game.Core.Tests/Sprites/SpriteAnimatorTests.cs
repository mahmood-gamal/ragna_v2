using Game.Core.Sprites;

namespace Game.Core.Tests.Sprites;

public class SpriteAnimatorTests
{
    [Fact]
    public void Loop_AdvancesAndWraps()
    {
        var a = new SpriteAnimator(SpriteSheetTests.Sheet(), "idle"); // 4 frames @ 4 fps
        a.Advance(0.3f);
        Assert.Equal(1, a.Frame);
        a.Advance(0.5f); // t = 0.8
        Assert.Equal(3, a.Frame);
        a.Advance(0.3f); // t = 1.1 -> wraps
        Assert.Equal(0, a.Frame);
        Assert.False(a.IsFinished);
    }

    [Fact]
    public void OneShot_HoldsLastFrameAndFinishes()
    {
        var a = new SpriteAnimator(SpriteSheetTests.Sheet(), "attack"); // 6 frames @ 12 fps = 0.5 s
        a.Advance(0.25f);
        Assert.Equal(3, a.Frame);
        Assert.False(a.IsFinished);
        a.Advance(1f);
        Assert.Equal(5, a.Frame);
        Assert.True(a.IsFinished);
    }

    [Fact]
    public void Play_SameAnimationKeepsTime_RestartResets()
    {
        var a = new SpriteAnimator(SpriteSheetTests.Sheet(), "walk");
        a.Advance(0.25f);
        a.Play("walk");
        Assert.Equal(2, a.Frame);
        a.Play("walk", restart: true);
        Assert.Equal(0, a.Frame);
    }

    [Fact]
    public void Play_DifferentAnimationStartsAtFrameZero()
    {
        var a = new SpriteAnimator(SpriteSheetTests.Sheet(), "walk");
        a.Advance(0.25f);
        a.Play("idle");
        Assert.Equal("idle", a.Current.Name);
        Assert.Equal(0, a.Frame);
    }

    [Fact]
    public void Speed_ScalesPlayback()
    {
        var a = new SpriteAnimator(SpriteSheetTests.Sheet(), "idle") { Speed = 2f };
        a.Advance(0.25f); // like 0.5 s
        Assert.Equal(2, a.Frame);
    }

    [Fact]
    public void SheetFrame_CombinesDirectionAndFrame()
    {
        var a = new SpriteAnimator(SpriteSheetTests.Sheet(), "walk");
        a.Advance(0.1f); // frame 1
        Assert.Equal((8 + 6) * 8 + 1, a.SheetFrame(SpriteDirection.East));
    }

    [Fact]
    public void UnknownAnimation_Throws() =>
        Assert.Throws<KeyNotFoundException>(() => new SpriteAnimator(SpriteSheetTests.Sheet(), "fly"));
}
