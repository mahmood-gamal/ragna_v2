namespace Game.Core.Map;

/// <summary>A monster spawn area on a map: <see cref="Count"/> monsters placed within <see cref="Radius"/> cells of (X, Z).</summary>
public sealed record SpawnDefinition(string Monster, int X, int Z, float Radius = 3f, int Count = 1);
