using System.Numerics;
using Game.Core.Movement;

namespace Game.Core.Tests.Movement;

public class HoldToMoveTrackerTests
{
    private static readonly MovementSettings Settings = new(MoveSpeed: 5f, HoldRepathInterval: 0.2f, HoldMinTargetDelta: 0.5f);

    private static readonly Vector3 A = new(1, 0, 1);
    private static readonly Vector3 Far = new(5, 0, 5);
    private static readonly Vector3 Near = new(1.1f, 0, 1.1f);

    [Fact]
    public void Press_IssuesImmediately()
    {
        var tracker = new HoldToMoveTracker(Settings);
        Assert.Equal(A, tracker.Update(true, A, 0.016f));
        Assert.True(tracker.IsHolding);
    }

    [Fact]
    public void NotPressed_NeverIssues()
    {
        var tracker = new HoldToMoveTracker(Settings);
        Assert.Null(tracker.Update(false, A, 1f));
        Assert.False(tracker.IsHolding);
    }

    [Fact]
    public void Holding_WaitsForInterval()
    {
        var tracker = new HoldToMoveTracker(Settings);
        tracker.Update(true, A, 0.016f);

        Assert.Null(tracker.Update(true, Far, 0.1f));
        Assert.Equal(Far, tracker.Update(true, Far, 0.15f)); // 0.25 s elapsed
    }

    [Fact]
    public void Holding_IgnoresSmallCursorMoves()
    {
        var tracker = new HoldToMoveTracker(Settings);
        tracker.Update(true, A, 0.016f);

        Assert.Null(tracker.Update(true, Near, 1f));
    }

    [Fact]
    public void Holding_TimerResetsAfterEachIssue()
    {
        var tracker = new HoldToMoveTracker(Settings);
        tracker.Update(true, A, 0f);
        Assert.Equal(Far, tracker.Update(true, Far, 0.3f));
        Assert.Null(tracker.Update(true, A, 0.1f));
        Assert.Equal(A, tracker.Update(true, A, 0.1f));
    }

    [Fact]
    public void ReleaseThenPress_IssuesAgainImmediately()
    {
        var tracker = new HoldToMoveTracker(Settings);
        tracker.Update(true, A, 0f);
        tracker.Update(false, null, 0.016f);

        Assert.Equal(A, tracker.Update(true, A, 0.016f));
    }

    [Fact]
    public void PressOverNothing_IssuesAsSoonAsCursorFindsGround()
    {
        var tracker = new HoldToMoveTracker(Settings);
        Assert.Null(tracker.Update(true, null, 0.016f));
        Assert.Equal(A, tracker.Update(true, A, 0.016f));
    }
}
