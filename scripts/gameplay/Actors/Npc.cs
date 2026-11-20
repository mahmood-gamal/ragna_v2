using Game.Core.Map;
using Game.Core.Sprites;
using Game.Gameplay.Fx;
using Game.Gameplay.Items;
using Game.Gameplay.Physics;
using Game.Gameplay.Sprites;
using Godot;

namespace Game.Gameplay.Actors;

/// <summary>
/// A talkable, non-combat character. A static body on the npcs layer (only for mouse picking; the player
/// walks through it), an idle 8-direction sprite, a blob shadow and a hover name tag. Built in code from map data.
/// </summary>
public partial class Npc : StaticBody3D, IHoverable
{
    private DirectionalSprite _sprite = null!;
    private Label3D _nameTag = null!;
    private float _idleYaw;

    public NpcDefinition Definition { get; private set; } = null!;
    public SpriteSheetDefinition Sheet { get; private set; } = null!;

    public static Npc Create(NpcDefinition definition, SpriteSheetDefinition sheet) =>
        new() { Definition = definition, Sheet = sheet, Name = $"Npc_{definition.Id}" };

    public override void _Ready()
    {
        CollisionLayer = PhysicsLayers.Npcs;
        CollisionMask = 0;
        AddChild(new CollisionShape3D
        {
            Shape = new CapsuleShape3D { Radius = 0.35f, Height = 1.5f },
            Position = new Vector3(0, 0.8f, 0),
        });

        _sprite = new DirectionalSprite { Name = "Sprite" };
        AddChild(_sprite);
        _sprite.Load(Sheet);
        _idleYaw = Definition.FacingDegrees;
        _sprite.FacingYawDegrees = _idleYaw;

        AddChild(new BlobShadow());
        float height = Sheet.AnchorY * Sheet.PixelSize;
        _nameTag = new Label3D
        {
            Text = Definition.Name,
            FontSize = 40,
            PixelSize = 0.006f,
            OutlineSize = 10,
            Modulate = new Color(0.75f, 0.95f, 0.75f),
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
            NoDepthTest = true,
            RenderPriority = 15,
            OutlineRenderPriority = 14,
            Layers = PhysicsLayers.RenderActors,
            Position = new Vector3(0, height + 0.35f, 0),
        };
        AddChild(_nameTag);
        SetHovered(false);
    }

    public void SetHovered(bool hovered)
    {
        // RO shows NPC names all the time; brighten on hover.
        _nameTag.Modulate = hovered ? new Color(1f, 1f, 0.7f) : new Color(0.75f, 0.95f, 0.75f);
        _sprite.Modulate = hovered ? new Color(1.2f, 1.2f, 1.2f) : Colors.White;
    }

    public void FaceToward(Vector3 worldPoint)
    {
        var d = worldPoint - GlobalPosition;
        if (d.X * d.X + d.Z * d.Z > 0.0001f)
            _sprite.FacingYawDegrees = Facing.YawDegrees(d.X, d.Z);
    }

    public void ResetFacing() => _sprite.FacingYawDegrees = _idleYaw;
}
