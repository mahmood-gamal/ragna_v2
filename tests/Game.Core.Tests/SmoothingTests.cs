namespace Game.Core.Tests;

public class SmoothingTests
{
    [Fact]
    public void ExpDecay_MovesTowardTargetWithoutOvershoot()
    {
        float v = Smoothing.ExpDecay(0f, 10f, 5f, 0.1f);
        Assert.InRange(v, 0.01f, 9.99f);
    }

    [Fact]
    public void ExpDecay_IsFrameRateIndependent()
    {
        float oneStep = Smoothing.ExpDecay(0f, 10f, 4f, 0.2f);
        float twoSteps = Smoothing.ExpDecay(Smoothing.ExpDecay(0f, 10f, 4f, 0.1f), 10f, 4f, 0.1f);
        Assert.Equal(oneStep, twoSteps, 4);
    }

    [Fact]
    public void ExpDecay_NonPositiveSharpnessSnaps() =>
        Assert.Equal(10f, Smoothing.ExpDecay(0f, 10f, 0f, 0.016f));
}
