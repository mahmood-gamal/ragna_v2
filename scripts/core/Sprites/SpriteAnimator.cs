namespace Game.Core.Sprites;

/// <summary>
/// Plays sprite sheet animations by time. Looping animations wrap; one-shot animations hold their last
/// frame and report <see cref="IsFinished"/>. Direction is independent of animation time, so turning
/// mid-walk keeps the walk cycle in step.
/// </summary>
public sealed class SpriteAnimator
{
    private readonly SpriteSheetDefinition _sheet;
    private float _time;

    public SpriteAnimator(SpriteSheetDefinition sheet, string initialAnimation)
    {
        _sheet = sheet;
        Current = sheet.Animation(initialAnimation);
    }

    public SpriteAnimationDefinition Current { get; private set; }

    /// <summary>Playback speed multiplier (e.g. walk cycle scaled to move speed, attack to attack speed).</summary>
    public float Speed { get; set; } = 1f;

    public int Frame { get; private set; }

    public bool IsFinished => !Current.Loop && _time * Current.Fps >= Current.Frames;

    /// <summary>Switches animation. Playing the current one again does nothing unless <paramref name="restart"/> is set.</summary>
    public void Play(string name, bool restart = false)
    {
        var next = _sheet.Animation(name);
        if (ReferenceEquals(next, Current) && !restart)
            return;
        Current = next;
        _time = 0f;
        Frame = 0;
    }

    public void Advance(float deltaSeconds)
    {
        _time += deltaSeconds * Speed;
        int raw = (int)MathF.Floor(_time * Current.Fps);
        if (Current.Loop)
        {
            float cycle = Current.Frames / Current.Fps;
            if (_time >= cycle)
                _time %= cycle; // keep time small so float precision never drifts
            Frame = raw % Current.Frames;
        }
        else
        {
            Frame = Math.Min(raw, Current.Frames - 1);
        }
    }

    public int SheetFrame(SpriteDirection direction) => _sheet.FrameIndex(Current.Name, direction, Frame);
}
