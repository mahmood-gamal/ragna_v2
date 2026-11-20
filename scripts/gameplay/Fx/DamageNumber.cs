using Game.Core.Combat;
using Game.Gameplay.Actors;
using Game.Gameplay.Physics;
using Godot;

namespace Game.Gameplay.Fx;

/// <summary>Floating combat text: rises, pops for criticals, fades and frees itself.</summary>
public static class DamageNumber
{
    private static readonly Color DamageToMonster = new(1f, 1f, 1f);
    private static readonly Color DamageToPlayer = new(1f, 0.35f, 0.3f);
    private static readonly Color CriticalColor = new(1f, 0.85f, 0.2f);
    private static readonly Color MissColor = new(0.65f, 0.8f, 1f);

    public static void Spawn(Actor victim, AttackResult result)
    {
        var world = victim.GetParent();
        if (world is null)
            return;

        bool crit = result.Outcome == AttackOutcome.Critical;
        string text = result.Outcome switch
        {
            AttackOutcome.Miss => "Miss",
            AttackOutcome.Critical => $"{result.Damage}!",
            _ => result.Damage.ToString(),
        };
        var color = result.Outcome == AttackOutcome.Miss ? MissColor
            : crit ? CriticalColor
            : victim is PlayerCharacter ? DamageToPlayer : DamageToMonster;

        var label = new Label3D
        {
            Text = text,
            FontSize = crit ? 72 : 56,
            PixelSize = 0.006f,
            OutlineSize = 14,
            OutlineModulate = new Color(0.05f, 0.04f, 0.08f),
            Modulate = color,
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
            NoDepthTest = true,
            Shaded = false,
            RenderPriority = 21,
            OutlineRenderPriority = 20,
            Layers = PhysicsLayers.RenderActors,
            TextureFilter = BaseMaterial3D.TextureFilterEnum.Linear,
        };
        world.AddChild(label);

        float jitter = (float)GD.RandRange(-0.25, 0.25);
        var start = victim.GlobalPosition + new Vector3(jitter, victim.VisualHeight + 0.45f, 0f);
        label.GlobalPosition = start;

        var tween = label.CreateTween();
        tween.SetParallel();
        tween.TweenProperty(label, "global_position", start + Vector3.Up * 0.9f, 0.8f)
            .SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
        if (crit)
        {
            label.Scale = Vector3.One * 1.6f;
            tween.TweenProperty(label, "scale", Vector3.One, 0.25f).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
        }
        tween.TweenProperty(label, "modulate:a", 0f, 0.3f).SetDelay(0.5f);
        tween.TweenProperty(label, "outline_modulate:a", 0f, 0.3f).SetDelay(0.5f);
        tween.Chain().TweenCallback(Callable.From(label.QueueFree));
    }
}
