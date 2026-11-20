using Game.Core.Actors;
using Game.Core.Combat;
using Game.Core.Config;
using Game.Core.Map;
using Game.Gameplay.Actors;
using Game.Gameplay.Camera;
using Game.Gameplay.Fx;
using Game.Gameplay.Player;
using Game.Gameplay.Util;
using Game.Gameplay.World;
using Godot;

namespace Game.Gameplay;

/// <summary>
/// Scene entry point: loads data, builds the terrain, bakes navigation, then wires the player, monsters,
/// camera and FX together. Holds no game rules itself.
/// </summary>
public partial class Main : Node3D
{
    [Export(PropertyHint.File, "*.json")] public string MapPath { get; set; } = "res://data/maps/field01.json";
    [Export(PropertyHint.File, "*.json")] public string TileCatalogPath { get; set; } = "res://data/tiles.json";
    [Export(PropertyHint.File, "*.json")] public string SettingsPath { get; set; } = "res://data/config/game_settings.json";
    [Export(PropertyHint.File, "*.json")] public string PlayerPath { get; set; } = "res://data/player/player.json";

    private readonly IRandomSource _rng = new SystemRandomSource();
    private NavigationRegion3D _navRegion = null!;
    private PlayerCharacter _player = null!;
    private PlayerInput _playerInput = null!;
    private MonsterSpawner _spawner = null!;
    private MapDefinition _map = null!;

    /// <summary>Raised once the world is built, navigation is ready and monsters are placed.</summary>
    public event Action? WorldReady;

    public PlayerCharacter Player => _player;
    public MonsterSpawner Spawner => _spawner;

    public override void _Ready()
    {
        _navRegion = GetNode<NavigationRegion3D>("NavRegion");
        var terrain = GetNode<GridMap>("NavRegion/Terrain");
        var water = GetNode<GridMap>("Water");
        _player = GetNode<PlayerCharacter>("Player");
        _playerInput = _player.GetNode<PlayerInput>("PlayerInput");
        _spawner = GetNode<MonsterSpawner>("Monsters");
        var cameraRig = GetNode<CameraRig>("CameraRig");
        var marker = GetNode<ClickMarker>("ClickMarker");

        GameSettings settings;
        PlayerDefinition playerDefinition;
        try
        {
            settings = GameSettings.Parse(ResFile.ReadText(SettingsPath));
            var tiles = TileCatalog.Parse(ResFile.ReadText(TileCatalogPath));
            _map = MapParser.Parse(ResFile.ReadText(MapPath), tiles);
            playerDefinition = PlayerDefinition.Parse(ResFile.ReadText(PlayerPath));
        }
        catch (Exception ex) when (ex is MapFormatException or FormatException or System.IO.IOException)
        {
            GD.PushError($"Failed to load game data: {ex.Message}");
            return;
        }

        using (var library = TileLibrary.Build(_map.Tiles))
            TerrainBuilder.Populate(terrain, water, library, MapLayout.Build(_map));

        // Spawn a little above the surface; the body settles onto the ground on its first physics frames.
        var spawn = MapLayout.CellCenter(_map, _map.Spawn).ToGodot() + Vector3.Up * 0.3f;
        _player.GlobalPosition = spawn;
        _player.RespawnPoint = spawn;
        _player.Configure(playerDefinition, settings.Progression, _rng);
        _player.Mover.MoveSpeed = settings.Movement.MoveSpeed;
        _player.Animation.WalkReferenceSpeed = settings.Movement.MoveSpeed;
        _player.Message += text => GD.Print(text);
        _playerInput.Configure(settings.Movement);
        _playerInput.InputEnabled = false;
        _playerInput.DestinationIssued += marker.ShowAt;

        cameraRig.Target = _player;
        cameraRig.Configure(settings.Camera);

        _navRegion.NavigationMesh = NavMeshBaker.CreateNavigationMesh();
        _navRegion.BakeFinished += OnNavBaked;
        GD.Print($"Loaded map '{_map.Name}' ({_map.Width}×{_map.Depth}); baking navmesh…");
        // GridMap builds its collision shapes in a deferred update, so the bake must wait one frame to see them.
        Callable.From(BakeNavigation).CallDeferred();
    }

    private async void BakeNavigation()
    {
        await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
        _navRegion.BakeNavigationMesh(onThread: true);
    }

    public override void _ExitTree()
    {
        // C# wrappers around engine resources release their references when collected. At shutdown the
        // physics server can stop before that happens and reports the tile collision shapes as leaked,
        // so collect once here while the servers are still alive.
        GC.Collect();
        GC.WaitForPendingFinalizers();
    }

    private async void OnNavBaked()
    {
        int polygons = _navRegion.NavigationMesh.GetPolygonCount();
        if (polygons == 0)
        {
            GD.PushError("Navmesh bake produced no polygons; click-to-move is disabled.");
            return;
        }

        // The navigation map only picks up the new mesh on a later sync; queries before that return nothing.
        var navMap = GetWorld3D().NavigationMap;
        long iteration = NavigationServer3D.MapGetIterationId(navMap);
        for (int i = 0; i < 120 && NavigationServer3D.MapGetIterationId(navMap) == iteration; i++)
            await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);

        try
        {
            _spawner.SpawnAll(_map, _player, _rng);
        }
        catch (Exception ex) when (ex is FormatException or System.IO.IOException)
        {
            GD.PushError($"Failed to spawn monsters: {ex.Message}");
        }

        _playerInput.InputEnabled = true;
        GD.Print($"Navmesh ready ({polygons} polygons); {_spawner.Monsters.Count()} monsters spawned.");
        WorldReady?.Invoke();
    }
}
