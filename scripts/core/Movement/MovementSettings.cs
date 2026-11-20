namespace Game.Core.Movement;

/// <param name="MoveSpeed">Walk speed in world units per second.</param>
/// <param name="HoldRepathInterval">While the button is held, the minimum seconds between new destinations.</param>
/// <param name="HoldMinTargetDelta">While held, the cursor must move at least this far before a new destination is sent.</param>
public sealed record MovementSettings(
    float MoveSpeed = 4.5f,
    float HoldRepathInterval = 0.15f,
    float HoldMinTargetDelta = 0.4f);
