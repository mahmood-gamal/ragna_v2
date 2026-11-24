using System.Text.Json;
using Game.Core.Ai;
using Game.Core.Stats;

namespace Game.Core.Actors;

/// <summary>A monster type, loaded from data/monsters/{id}.json.</summary>
public sealed record MonsterDefinition(
    string Id,
    string Name,
    string Sprite,
    int Level,
    BaseStats BaseStats,
    float BaseAttackDelay,
    DerivedOverrides Overrides,
    float MoveSpeed,
    float AttackRange,
    MonsterBehavior Behavior,
    int ExpReward,
    float RespawnSeconds,
    float CollisionRadius,
    float CollisionHeight,
    IReadOnlyList<DropEntry> Drops,
    ZenyDrop? Zeny = null)
{
    public StatSheet CreateStatSheet() => new(Level, BaseStats, BaseAttackDelay) { Overrides = Overrides };

    public static MonsterDefinition Parse(string json)
    {
        var f = DefinitionJson.Deserialize<MonsterFile>(json, "Monster");
        if (string.IsNullOrWhiteSpace(f.Id)) throw new FormatException("Monster needs an id.");
        if (string.IsNullOrWhiteSpace(f.Sprite)) throw new FormatException($"Monster '{f.Id}' needs a sprite.");

        if (f.Zeny is { } z && (z.Min < 0 || z.Max < z.Min || z.Chance is < 0 or > 1))
            throw new FormatException($"Monster '{f.Id}': zeny needs 0 <= min <= max and a chance of 0-1.");

        int[]? atk = f.Atk;
        if (atk is not null && (atk.Length != 2 || atk[0] > atk[1] || atk[0] < 0))
            throw new FormatException($"Monster '{f.Id}': atk must be [min, max].");

        return new MonsterDefinition(
            f.Id,
            f.Name ?? f.Id,
            f.Sprite,
            Math.Max(1, f.Level),
            f.BaseStats?.ToBaseStats() ?? new BaseStats(1, 1, 1, 1, 1, 1),
            f.BaseAttackDelay is > 0 ? f.BaseAttackDelay.Value : 1.5f,
            new DerivedOverrides(f.MaxHp, atk?[0], atk?[1], f.Def),
            f.MoveSpeed is > 0 ? f.MoveSpeed.Value : 2.5f,
            f.AttackRange is > 0 ? f.AttackRange.Value : 1.2f,
            f.Behavior ?? new MonsterBehavior(),
            Math.Max(0, f.ExpReward),
            f.RespawnSeconds is >= 0 ? f.RespawnSeconds.Value : 10f,
            f.CollisionRadius is > 0 ? f.CollisionRadius.Value : 0.35f,
            f.CollisionHeight is > 0 ? f.CollisionHeight.Value : 1f,
            f.Drops ?? [],
            f.Zeny);
    }

    private sealed record MonsterFile(
        string? Id, string? Name, string? Sprite, int Level, StatsJson? BaseStats, float? BaseAttackDelay,
        int? MaxHp, int[]? Atk, int? Def, float? MoveSpeed, float? AttackRange, MonsterBehavior? Behavior,
        int ExpReward, float? RespawnSeconds, float? CollisionRadius, float? CollisionHeight, List<DropEntry>? Drops,
        ZenyDrop? Zeny);
}

/// <summary>An item a monster may drop. Chance is 0–1. Used from M4.</summary>
public sealed record DropEntry(string Item, float Chance, int Min = 1, int Max = 1);

/// <summary>Zeny a monster may drop as a pile on the ground: a random amount in [Min, Max] with the given chance.</summary>
public sealed record ZenyDrop(int Min, int Max, float Chance = 1f);

/// <summary>The player's starting setup, loaded from data/player/player.json.</summary>
public sealed record PlayerDefinition(
    string Name,
    string Sprite,
    int Level,
    BaseStats BaseStats,
    int StatPoints,
    float BaseAttackDelay,
    float AttackRange)
{
    public static PlayerDefinition Parse(string json)
    {
        var f = DefinitionJson.Deserialize<PlayerFile>(json, "Player");
        if (string.IsNullOrWhiteSpace(f.Sprite)) throw new FormatException("Player needs a sprite.");
        return new PlayerDefinition(
            f.Name ?? "Player",
            f.Sprite,
            Math.Max(1, f.Level),
            f.BaseStats?.ToBaseStats() ?? new BaseStats(1, 1, 1, 1, 1, 1),
            Math.Max(0, f.StatPoints),
            f.BaseAttackDelay is > 0 ? f.BaseAttackDelay.Value : 1f,
            f.AttackRange is > 0 ? f.AttackRange.Value : 1.5f);
    }

    private sealed record PlayerFile(
        string? Name, string? Sprite, int Level, StatsJson? BaseStats, int StatPoints, float? BaseAttackDelay, float? AttackRange);
}

internal sealed record StatsJson(int Str = 1, int Agi = 1, int Vit = 1, int Int = 1, int Dex = 1, int Luk = 1)
{
    public BaseStats ToBaseStats() => new(Str, Agi, Vit, Int, Dex, Luk);
}

internal static class DefinitionJson
{
    // Also used by item and shop files.
    public static T Deserialize<T>(string json, string what) where T : class
    {
        try
        {
            return JsonSerializer.Deserialize<T>(json, JsonDefaults.Options) ?? throw new FormatException($"{what} JSON is empty.");
        }
        catch (JsonException ex)
        {
            throw new FormatException($"{what} JSON is invalid: {ex.Message}", ex);
        }
    }
}
