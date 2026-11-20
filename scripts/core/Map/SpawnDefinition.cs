namespace Game.Core.Map;

/// <summary>A monster spawn area on a map: <see cref="Count"/> monsters placed within <see cref="Radius"/> cells of (X, Z).</summary>
public sealed record SpawnDefinition(string Monster, int X, int Z, float Radius = 3f, int Count = 1);

/// <summary>A non-combat character placed on the map. Clicking it starts <see cref="Dialogue"/>.</summary>
/// <param name="FacingDegrees">World yaw the NPC faces when idle (0 = north, 180 = south / toward the default camera).</param>
public sealed record NpcDefinition(string Id, string Name, string Sprite, int X, int Z, string Dialogue, float FacingDegrees = 180f);

/// <summary>
/// An invisible area that starts <see cref="Dialogue"/> when the player walks in.
/// With a <see cref="Flag"/>, it fires once: the flag is set when it plays and the trigger stays quiet after.
/// </summary>
public sealed record StoryTriggerDefinition(string Id, int X, int Z, string Dialogue, float Radius = 1.5f, string? Flag = null);
