using Game.Core.Actors;
using Game.Core.Combat;
using Game.Core.Map;
using Game.Core.Sprites;
using Game.Gameplay.Util;
using Godot;

namespace Game.Gameplay.Actors;

/// <summary>
/// Creates the map's monsters and respawns them after their definition's respawn time,
/// at a random navmesh point inside their spawn area. Grants EXP to the player on kills.
/// </summary>
public partial class MonsterSpawner : Node3D
{
    [Export] public PackedScene? MonsterScene { get; set; }
    [Export] public string MonsterDataFolder { get; set; } = "res://data/monsters";

    private readonly Dictionary<string, MonsterDefinition> _definitions = new();
    private readonly Dictionary<string, SpriteSheetDefinition> _sheets = new();
    private MapDefinition _map = null!;
    private PlayerCharacter _player = null!;
    private IRandomSource _rng = null!;

    public event Action<Monster>? MonsterKilled;

    public IEnumerable<Monster> Monsters => GetChildren().OfType<Monster>();

    /// <summary>Spawns every monster in the map. The navmesh must be ready (spawn points snap to it).</summary>
    public void SpawnAll(MapDefinition map, PlayerCharacter player, IRandomSource rng)
    {
        _map = map;
        _player = player;
        _rng = rng;

        foreach (var area in map.MonsterSpawns)
        {
            var definition = Definition(area.Monster);
            for (int i = 0; i < area.Count; i++)
            {
                var monster = MonsterScene!.Instantiate<Monster>();
                monster.Name = $"{definition.Id}_{area.X}_{area.Z}_{i}";
                AddChild(monster);
                monster.Initialize(definition, Sheet(definition.Sprite), player, rng);
                monster.Died += _ => OnMonsterDied(monster, area);
                monster.Respawn(PickPoint(area));
            }
        }
    }

    private void OnMonsterDied(Monster monster, SpawnDefinition area)
    {
        if (monster.Killer == _player)
            _player.GrantExp(monster.Definition.ExpReward);
        MonsterKilled?.Invoke(monster);

        var timer = GetTree().CreateTimer(monster.Definition.RespawnSeconds, processAlways: false);
        timer.Timeout += () =>
        {
            if (IsInstanceValid(monster))
                monster.Respawn(PickPoint(area));
        };
    }

    private Vector3 PickPoint(SpawnDefinition area)
    {
        var map = GetWorld3D().NavigationMap;
        for (int attempt = 0; attempt < 8; attempt++)
        {
            float angle = _rng.NextFloat() * Mathf.Tau;
            float radius = Mathf.Sqrt(_rng.NextFloat()) * area.Radius;
            int x = Mathf.Clamp(Mathf.RoundToInt(area.X + Mathf.Cos(angle) * radius), 0, _map.Width - 1);
            int z = Mathf.Clamp(Mathf.RoundToInt(area.Z + Mathf.Sin(angle) * radius), 0, _map.Depth - 1);
            var cell = _map.At(x, z);
            if (_map.Tiles[cell.TileCode].Kind != TileKind.Ground)
                continue;
            var wanted = MapLayout.CellCenter(_map, new GridPoint(x, z)).ToGodot();
            var onMesh = NavigationServer3D.MapGetClosestPoint(map, wanted);
            if (onMesh.DistanceTo(wanted) < 1f)
                return onMesh;
        }
        // Fall back to the area's center cell, on the mesh if possible.
        var center = MapLayout.CellCenter(_map, new GridPoint(area.X, area.Z)).ToGodot();
        var snapped = NavigationServer3D.MapGetClosestPoint(map, center);
        return snapped.DistanceTo(center) < 2f ? snapped : center + Vector3.Up * 0.3f;
    }

    private MonsterDefinition Definition(string id)
    {
        if (!_definitions.TryGetValue(id, out var definition))
            _definitions[id] = definition = MonsterDefinition.Parse(ResFile.ReadText($"{MonsterDataFolder}/{id}.json"));
        return definition;
    }

    private SpriteSheetDefinition Sheet(string path)
    {
        if (!_sheets.TryGetValue(path, out var sheet))
            _sheets[path] = sheet = SpriteSheetDefinition.Parse(ResFile.ReadText(path));
        return sheet;
    }
}
