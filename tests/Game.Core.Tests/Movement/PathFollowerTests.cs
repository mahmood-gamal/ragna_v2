using System.Numerics;
using Game.Core.Movement;

namespace Game.Core.Tests.Movement;

public class PathFollowerTests
{
    [Fact]
    public void NoPath_SteerReturnsNull()
    {
        var follower = new PathFollower();
        Assert.False(follower.HasPath);
        Assert.Null(follower.Steer(Vector3.Zero));
    }

    [Fact]
    public void Steer_ReturnsHorizontalOffsetToCurrentWaypoint()
    {
        var follower = new PathFollower();
        follower.SetPath([new Vector3(3, 2, 4)]);

        Assert.Equal(new Vector3(3, 0, 4), follower.Steer(Vector3.Zero));
    }

    [Fact]
    public void Steer_SkipsWaypointsWithinRadius_IgnoringHeight()
    {
        var follower = new PathFollower(arriveRadius: 0.1f);
        // First waypoint is directly above the actor (navmesh floats); it must count as reached.
        follower.SetPath([new Vector3(0, 0.4f, 0), new Vector3(5, 0, 0)]);

        Assert.Equal(new Vector3(5, 0, 0), follower.Steer(Vector3.Zero));
        Assert.Equal(new Vector3(5, 0, 0), follower.CurrentWaypoint);
    }

    [Fact]
    public void Steer_ReturnsNullOnceFinalWaypointReached()
    {
        var follower = new PathFollower(arriveRadius: 0.1f);
        follower.SetPath([new Vector3(1, 0, 0), new Vector3(2, 0, 0)]);

        Assert.NotNull(follower.Steer(Vector3.Zero));
        Assert.NotNull(follower.Steer(new Vector3(1, 0, 0)));
        Assert.Null(follower.Steer(new Vector3(1.95f, 0.3f, 0)));
        Assert.False(follower.HasPath);
    }

    [Fact]
    public void SetPath_ReplacesPreviousPathAndRestarts()
    {
        var follower = new PathFollower();
        follower.SetPath([new Vector3(1, 0, 0)]);
        follower.Steer(new Vector3(1, 0, 0));

        follower.SetPath([new Vector3(0, 0, 9)]);
        Assert.Equal(new Vector3(0, 0, 9), follower.Steer(Vector3.Zero));
    }

    [Fact]
    public void Clear_DropsThePath()
    {
        var follower = new PathFollower();
        follower.SetPath([new Vector3(1, 0, 0)]);
        follower.Clear();
        Assert.Null(follower.Steer(Vector3.Zero));
    }
}
