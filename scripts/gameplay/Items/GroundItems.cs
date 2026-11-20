using Game.Core.Items;
using Godot;

namespace Game.Gameplay.Items;

/// <summary>Parent for dropped items; scatters each drop a little around the drop point.</summary>
public partial class GroundItems : Node3D
{
    public void Drop(ItemDefinition item, int count, Vector3 position)
    {
        var node = GroundItem.Create(item, count);
        AddChild(node);
        float angle = (float)GD.RandRange(0, Mathf.Tau);
        float radius = (float)GD.RandRange(0.2, 0.6);
        var p = position + new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
        // Keep it on walkable ground so the player can reach it.
        node.GlobalPosition = NavigationServer3D.MapGetClosestPoint(GetWorld3D().NavigationMap, p) - new Vector3(0, 0.15f, 0);
    }

    public void Clear()
    {
        foreach (var child in GetChildren())
            child.QueueFree();
    }
}
