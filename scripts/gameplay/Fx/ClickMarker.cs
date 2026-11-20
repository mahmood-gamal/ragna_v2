using Game.Gameplay.Physics;
using Godot;

namespace Game.Gameplay.Fx;

/// <summary>A flat ring shown at the move destination that shrinks and fades out.</summary>
public partial class ClickMarker : Node3D
{
    [Export] public float Lifetime { get; set; } = 0.45f;
    [Export] public Color Tint { get; set; } = new(1f, 0.95f, 0.5f, 0.9f);

    private MeshInstance3D _ring = null!;
    private StandardMaterial3D _material = null!;
    private float _age;

    public override void _Ready()
    {
        _material = new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            AlbedoColor = Tint,
            NoDepthTest = true,
        };
        _ring = new MeshInstance3D
        {
            Mesh = new TorusMesh { InnerRadius = 0.22f, OuterRadius = 0.3f, Rings = 24, RingSegments = 6 },
            MaterialOverride = _material,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            Layers = PhysicsLayers.RenderActors,
            Scale = new Vector3(1f, 0.15f, 1f),
        };
        AddChild(_ring);
        Visible = false;
    }

    public void ShowAt(Vector3 position)
    {
        GlobalPosition = position + Vector3.Up * 0.05f;
        _age = 0f;
        Visible = true;
    }

    public override void _Process(double delta)
    {
        if (!Visible)
            return;

        _age += (float)delta;
        float t = Mathf.Clamp(_age / Lifetime, 0f, 1f);
        float size = Mathf.Lerp(1.4f, 0.7f, t);
        _ring.Scale = new Vector3(size, 0.15f, size);
        _material.AlbedoColor = Tint with { A = Tint.A * (1f - t) };
        if (t >= 1f)
            Visible = false;
    }
}
