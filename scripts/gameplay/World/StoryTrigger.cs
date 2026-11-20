using Game.Core.Map;
using Game.Gameplay.Actors;
using Game.Gameplay.Physics;
using Godot;

namespace Game.Gameplay.World;

/// <summary>An invisible cylinder that raises <see cref="Entered"/> when the player walks into it.</summary>
public partial class StoryTrigger : Area3D
{
    public StoryTriggerDefinition Definition { get; private set; } = null!;

    public event Action<StoryTrigger>? Entered;

    public static StoryTrigger Create(StoryTriggerDefinition definition) =>
        new() { Definition = definition, Name = $"Trigger_{definition.Id}" };

    public override void _Ready()
    {
        CollisionLayer = 0;
        CollisionMask = PhysicsLayers.Player;
        Monitoring = true;
        Monitorable = false;
        AddChild(new CollisionShape3D
        {
            Shape = new CylinderShape3D { Radius = Definition.Radius, Height = 3f },
            Position = new Vector3(0, 1f, 0),
        });
        BodyEntered += body =>
        {
            if (body is PlayerCharacter)
                Entered?.Invoke(this);
        };
    }
}
