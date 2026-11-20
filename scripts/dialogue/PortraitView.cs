using Game.Core.Dialogue;
using Godot;
using Expression = Game.Core.Dialogue.Expression;

namespace Game.Dialogue;

/// <summary>
/// One portrait slot. Fades/slides in and out, swaps expressions, and dims plus shrinks slightly when
/// someone else is speaking. Alpha lives on <see cref="CanvasItem.Modulate"/> (for fades) and the
/// dim tint on the image's SelfModulate, so the two animations never fight.
/// </summary>
public partial class PortraitView : Control
{
    public const float PortraitWidth = 384f;
    public const float PortraitHeight = 512f;
    private const float InactiveScale = 0.94f;
    private static readonly Color InactiveTint = new(0.45f, 0.45f, 0.52f);
    private const float SlideDistance = 140f;
    private const float TransitionTime = 0.28f;

    private TextureRect _image = null!;
    private Tween? _moveTween;
    private Tween? _focusTween;
    private DialogueCharacter? _character;
    private Expression _expression;

    public string? CharacterId => _character?.Id;
    public bool Occupied => _character is not null;

    /// <summary>-1 slides in from the left edge, +1 from the right.</summary>
    public float EntrySide { get; set; } = -1f;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        Size = new Vector2(PortraitWidth, PortraitHeight);
        PivotOffset = new Vector2(PortraitWidth / 2f, PortraitHeight); // scale from the bottom center
        _image = new TextureRect
        {
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            TextureFilter = TextureFilterEnum.Nearest,
            MouseFilter = MouseFilterEnum.Ignore,
        };
        _image.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(_image);
        Modulate = new Color(1, 1, 1, 0);
        Visible = false;
    }

    public void Enter(DialogueCharacter character, Expression expression, bool flip, PortraitTransition transition, float restX)
    {
        _character = character;
        SetTexture(expression);
        _image.FlipH = flip;
        Visible = true;
        SetActive(true, instant: true);

        _moveTween?.Kill();
        float startX = transition == PortraitTransition.Slide ? restX + EntrySide * SlideDistance : restX;
        Position = new Vector2(startX, Position.Y);
        Modulate = new Color(1, 1, 1, transition == PortraitTransition.None ? 1 : 0);
        if (transition == PortraitTransition.None)
            return;
        _moveTween = CreateTween().SetParallel();
        _moveTween.TweenProperty(this, "modulate:a", 1f, TransitionTime);
        _moveTween.TweenProperty(this, "position:x", restX, TransitionTime).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
    }

    public void Exit(PortraitTransition transition)
    {
        _character = null;
        _moveTween?.Kill();
        if (transition == PortraitTransition.None)
        {
            Clear();
            return;
        }
        _moveTween = CreateTween().SetParallel();
        _moveTween.TweenProperty(this, "modulate:a", 0f, TransitionTime);
        if (transition == PortraitTransition.Slide)
            _moveTween.TweenProperty(this, "position:x", Position.X + EntrySide * SlideDistance, TransitionTime)
                .SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.In);
        _moveTween.Chain().TweenCallback(Callable.From(Clear));
    }

    public void SetExpression(Expression expression)
    {
        if (_character is null || expression == _expression)
            return;
        SetTexture(expression);
        // A tiny bounce so the change reads even on placeholder art.
        Scale = Scale * 1.03f;
        CreateTween().TweenProperty(this, "scale", Vector2.One * (_focused ? 1f : InactiveScale), 0.12f);
    }

    private bool _focused = true;

    public void SetActive(bool active, bool instant = false)
    {
        _focused = active;
        var tint = active ? Colors.White : InactiveTint;
        var scale = Vector2.One * (active ? 1f : InactiveScale);
        _focusTween?.Kill();
        if (instant)
        {
            _image.SelfModulate = tint;
            Scale = scale;
            return;
        }
        _focusTween = CreateTween().SetParallel();
        _focusTween.TweenProperty(_image, "self_modulate", tint, 0.18f);
        _focusTween.TweenProperty(this, "scale", scale, 0.18f);
    }

    /// <summary>Snaps the resting position (window resized).</summary>
    public void PlaceAt(float restX, float bottomY)
    {
        Position = new Vector2(restX, bottomY - PortraitHeight);
    }

    public void Clear()
    {
        _moveTween?.Kill();
        _character = null;
        _image.Texture = null;
        Modulate = new Color(1, 1, 1, 0);
        Visible = false;
    }

    private void SetTexture(Expression expression)
    {
        _expression = expression;
        string path = _character!.PortraitPath(expression);
        if (!ResourceLoader.Exists(path))
        {
            GD.PushWarning($"Missing portrait {path}; falling back to neutral.");
            path = _character.PortraitPath(Expression.Neutral);
        }
        _image.Texture = ResourceLoader.Exists(path) ? GD.Load<Texture2D>(path) : null;
    }
}
