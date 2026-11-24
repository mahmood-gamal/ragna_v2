using System.Text.Json;
using System.Text.Json.Serialization;

namespace Game.Core.Session;

/// <summary>
/// Everything written to the save file. Plain records so System.Text.Json round-trips them;
/// <see cref="Version"/> lets later milestones migrate older saves.
/// </summary>
public sealed record SaveData(
    int Version,
    DateTimeOffset SavedAt,
    string Map,
    PlayerSave Player,
    IReadOnlyList<InventorySlotSave> Inventory,
    IReadOnlyDictionary<string, bool> Flags,
    int Zeny = 0,
    IReadOnlyDictionary<string, string>? Equipment = null)
{
    /// <summary>2: zeny and equipment (version 1 saves load with none).</summary>
    public const int CurrentVersion = 2;
}

public sealed record PlayerSave(
    string Name,
    int Level,
    long Exp,
    int StatPoints,
    StatsSave BaseStats,
    int Hp,
    int Sp,
    PositionSave Position);

public sealed record StatsSave(int Str, int Agi, int Vit, int Int, int Dex, int Luk);

public sealed record PositionSave(float X, float Y, float Z);

public sealed record InventorySlotSave(int Slot, string Item, int Count);

public static class SaveSerializer
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.Never,
    };

    public static string Serialize(SaveData data) => JsonSerializer.Serialize(data, Options);

    /// <exception cref="FormatException">The text isn't a readable save, or it's from a newer version.</exception>
    public static SaveData Deserialize(string json)
    {
        SaveData? data;
        try
        {
            data = JsonSerializer.Deserialize<SaveData>(json, Options);
        }
        catch (JsonException ex)
        {
            throw new FormatException($"Save file is corrupt: {ex.Message}", ex);
        }

        if (data?.Player is null || data.Player.BaseStats is null || data.Player.Position is null)
            throw new FormatException("Save file is missing player data.");
        if (data.Version > SaveData.CurrentVersion)
            throw new FormatException($"Save file version {data.Version} is newer than this game ({SaveData.CurrentVersion}).");
        if (data.Version < 1)
            throw new FormatException($"Save file version {data.Version} is not supported.");

        return data with
        {
            Inventory = data.Inventory ?? [],
            Flags = data.Flags ?? new Dictionary<string, bool>(),
            Zeny = Math.Max(0, data.Zeny),
            Equipment = data.Equipment ?? new Dictionary<string, string>(),
        };
    }
}
