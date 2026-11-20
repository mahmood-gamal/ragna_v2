using Game.Core.Sprites;
using Game.Gameplay.Movement;
using Godot;

namespace Game.Gameplay.Sprites;

/// <summary>
/// Chooses the sprite's animation and facing from its mover: walk while moving, idle otherwise.
/// One-shot animations started through <see cref="PlayOneShot"/> (e.g. attacks) play to the end before it takes over again.
/// </summary>
public partial class ActorAnimation : Node
{
    [Export] public NavMover? Mover { get; set; }
    [Export] public DirectionalSprite? Sprite { get; set; }

    /// <summary>Move speed at which the walk cycle plays at its authored fps; faster movers animate faster.</summary>
    [Export] public float WalkReferenceSpeed { get; set; } = 4.5f;

    private bool _oneShotActive;

    public void PlayOneShot(string animation, float speed = 1f)
    {
        if (Sprite?.Animator is not { } animator)
            return;
        Sprite.Play(animation, restart: true);
        animator.Speed = speed;
        _oneShotActive = true;
    }

    /// <summary>Turns the sprite toward a world point without moving (e.g. to face an attack target).</summary>
    public void FaceToward(Vector3 worldPoint)
    {
        if (Sprite is null || Mover is null)
            return;
        var d = worldPoint - Mover.GetParent<Node3D>().GlobalPosition;
        if (d.X * d.X + d.Z * d.Z > 0.0001f)
            Mover.FaceDirection(new Vector3(d.X, 0f, d.Z).Normalized());
    }

    public override void _Process(double delta)
    {
        if (Sprite?.Animator is not { } animator || Mover is null)
            return;

        Sprite.FacingYawDegrees = Facing.YawDegrees(Mover.Facing.X, Mover.Facing.Z);

        if (_oneShotActive)
        {
            if (!animator.IsFinished && !Mover.IsMoving)
                return;
            _oneShotActive = false;
        }

        if (Mover.IsMoving)
        {
            Sprite.Play("walk");
            animator.Speed = WalkReferenceSpeed > 0f ? Mover.MoveSpeed / WalkReferenceSpeed : 1f;
        }
        else
        {
            Sprite.Play("idle");
            animator.Speed = 1f;
        }
    }
}
