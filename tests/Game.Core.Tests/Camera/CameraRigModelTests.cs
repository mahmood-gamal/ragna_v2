using Game.Core.Camera;

namespace Game.Core.Tests.Camera;

public class CameraRigModelTests
{
    private static CameraRigModel Model(float min = 8, float max = 20, float start = 14, float step = 2) =>
        new(new CameraSettings(MinDistance: min, MaxDistance: max, DefaultDistance: start, ZoomStep: step));

    [Fact]
    public void StartsAtStepZeroAndDefaultDistance()
    {
        var model = Model();
        Assert.Equal(0, model.YawStep);
        Assert.Equal(0f, model.TargetYawDegrees);
        Assert.Equal(14f, model.TargetDistance);
    }

    [Fact]
    public void RotateLeftAndRight_Step45Degrees()
    {
        var model = Model();
        model.RotateLeft();
        Assert.Equal(1, model.YawStep);
        Assert.Equal(45f, model.TargetYawDegrees);

        model.RotateRight();
        model.RotateRight();
        Assert.Equal(7, model.YawStep);
        Assert.Equal(-45f, model.TargetYawDegrees);
    }

    [Fact]
    public void FullTurn_WrapsStepButKeepsYawContinuous()
    {
        var model = Model();
        for (int i = 0; i < 9; i++)
            model.RotateLeft();

        Assert.Equal(1, model.YawStep);
        Assert.Equal(405f, model.TargetYawDegrees); // continues past 360 so easing never jumps
    }

    [Fact]
    public void Zoom_InAndOut_ClampsToLimits()
    {
        var model = Model();
        model.Zoom(1);
        Assert.Equal(12f, model.TargetDistance);

        model.Zoom(10);
        Assert.Equal(8f, model.TargetDistance);

        model.Zoom(-100);
        Assert.Equal(20f, model.TargetDistance);
    }

    [Fact]
    public void DefaultDistanceOutsideLimits_IsClamped() =>
        Assert.Equal(20f, Model(start: 50).TargetDistance);

    [Fact]
    public void MinAboveMax_Throws() =>
        Assert.Throws<ArgumentException>(() => Model(min: 30, max: 10));
}
