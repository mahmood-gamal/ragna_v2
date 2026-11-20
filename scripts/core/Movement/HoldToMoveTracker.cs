using System.Numerics;

namespace Game.Core.Movement;

/// <summary>
/// Decides when click-and-hold movement should send a new destination.
/// A fresh press always sends one; holding re-sends at most every <see cref="MovementSettings.HoldRepathInterval"/>
/// seconds, and only once the cursor target has moved by <see cref="MovementSettings.HoldMinTargetDelta"/>.
/// </summary>
public sealed class HoldToMoveTracker
{
    private readonly MovementSettings _settings;
    private bool _wasDown;
    private float _sinceLastIssue;
    private Vector3? _lastIssued;

    public HoldToMoveTracker(MovementSettings settings) => _settings = settings;

    public bool IsHolding => _wasDown;

    /// <param name="buttonDown">Whether the move button is currently held.</param>
    /// <param name="cursorTarget">Where the cursor points on the ground, or null if it points at nothing.</param>
    /// <param name="deltaSeconds">Time since the previous update.</param>
    /// <returns>The destination to send now, or null.</returns>
    public Vector3? Update(bool buttonDown, Vector3? cursorTarget, float deltaSeconds)
    {
        if (!buttonDown)
        {
            _wasDown = false;
            _lastIssued = null;
            return null;
        }

        bool pressedNow = !_wasDown;
        _wasDown = true;
        _sinceLastIssue += deltaSeconds;

        if (cursorTarget is not { } target)
            return null;

        bool shouldIssue = pressedNow || _lastIssued is null
            || (_sinceLastIssue >= _settings.HoldRepathInterval
                && Vector3.Distance(target, _lastIssued.Value) >= _settings.HoldMinTargetDelta);

        if (!shouldIssue)
            return null;

        _lastIssued = target;
        _sinceLastIssue = 0f;
        return target;
    }
}
