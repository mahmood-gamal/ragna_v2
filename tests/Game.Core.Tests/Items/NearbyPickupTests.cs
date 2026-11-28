using System.Numerics;
using Game.Core.Items;

namespace Game.Core.Tests.Items;

public class NearbyPickupTests
{
    [Fact]
    public void Closest_PicksTheNearestItemInRange()
    {
        var items = new[] { new Vector3(3, 0, 0), new Vector3(0, 0, 1), new Vector3(1, 0, 1) };
        Assert.Equal(1, NearbyPickup.Closest(Vector3.Zero, items));
    }

    [Fact]
    public void Closest_IgnoresHeight()
    {
        var items = new[] { new Vector3(1.5f, 0, 0), new Vector3(1, 5, 0) };
        Assert.Equal(1, NearbyPickup.Closest(Vector3.Zero, items));
    }

    [Fact]
    public void Closest_ReturnsNullWhenNothingIsInRange()
    {
        Assert.Null(NearbyPickup.Closest(Vector3.Zero, [new Vector3(10, 0, 0)], radius: 3f));
        Assert.Null(NearbyPickup.Closest(Vector3.Zero, []));
    }

    [Fact]
    public void Closest_IncludesTheEdgeOfTheRadius() =>
        Assert.Equal(0, NearbyPickup.Closest(Vector3.Zero, [new Vector3(0, 0, 3)], radius: 3f));

    [Fact]
    public void Closest_KeepsTheFirstOnATie()
    {
        var items = new[] { new Vector3(1, 0, 0), new Vector3(-1, 0, 0) };
        Assert.Equal(0, NearbyPickup.Closest(Vector3.Zero, items));
    }
}
