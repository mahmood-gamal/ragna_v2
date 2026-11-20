using System.Text.Json;
using Game.Core.Camera;
using Game.Core.Dialogue;
using Game.Core.Movement;
using Game.Core.Stats;

namespace Game.Core.Config;

/// <summary>Global tuning loaded from data/config/game_settings.json. Missing sections fall back to defaults.</summary>
public sealed record GameSettings(CameraSettings Camera, MovementSettings Movement, ExpCurve Progression, DialogueSettings Dialogue)
{
    public static GameSettings Default { get; } = new(new CameraSettings(), new MovementSettings(), new ExpCurve(), new DialogueSettings());

    public static GameSettings Parse(string json)
    {
        SettingsFile? file;
        try
        {
            file = JsonSerializer.Deserialize<SettingsFile>(json, JsonDefaults.Options);
        }
        catch (JsonException ex)
        {
            throw new FormatException($"Game settings JSON is invalid: {ex.Message}", ex);
        }

        var settings = new GameSettings(
            file?.Camera ?? new CameraSettings(), file?.Movement ?? new MovementSettings(), file?.Progression ?? new ExpCurve(),
            file?.Dialogue ?? new DialogueSettings());
        Validate(settings);
        return settings;
    }

    private static void Validate(GameSettings s)
    {
        if (s.Camera.MinDistance <= 0 || s.Camera.MinDistance > s.Camera.MaxDistance)
            throw new FormatException("camera.minDistance must be > 0 and <= camera.maxDistance.");
        if (s.Camera.FovDegrees is <= 1 or >= 179)
            throw new FormatException("camera.fovDegrees must be between 1 and 179.");
        if (s.Movement.MoveSpeed <= 0)
            throw new FormatException("movement.moveSpeed must be > 0.");
        if (s.Progression.Base <= 0 || s.Progression.Growth < 1f || s.Progression.MaxLevel < 2)
            throw new FormatException("progression needs base > 0, growth >= 1 and maxLevel >= 2.");
    }

    private sealed record SettingsFile(CameraSettings? Camera, MovementSettings? Movement, ExpCurve? Progression, DialogueSettings? Dialogue);
}
