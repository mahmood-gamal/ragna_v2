using Game.Core.Config;
using Game.Core.Map;
using Game.Gameplay.Camera;
using Game.Gameplay.Fx;
using Game.Gameplay.Movement;
using Game.Gameplay.Player;
using Game.Gameplay.Util;
using Game.Gameplay.World;
using Godot;

namespace Game.Gameplay;

/// <summary>
/// Scene entry point: loads data, builds the terrain, bakes navigation, then wires the player, camera and FX.
/// Holds no game rules itself.
/// </summary>
public partial class Main : Node3D
{
    [Export(PropertyHint.File, "*.json")] public string MapPath { get; set; } = "res://data/maps/field01.json";
    [Export(PropertyHint.File, "*.json")] public string TileCatalogPath { get; set; } = "res://data/tiles.json";
    [Export(PropertyHint.File, "*.json")] public string SettingsPath { get; set; } = "res://data/config/game_settings.json";

    private NavigationRegion3D _navRegion = null!;
    private PlayerInput _playerInput = null!;

    public override void _Ready()
    {
        _navRegion = GetNode<NavigationRegion3D>("NavRegion");
        var terrain = GetNode<GridMap>("NavRegion/Terrain");
        var water = GetNode<GridMap>("Water");
        var player = GetNode<CharacterBody3D>("Player");
        var mover = player.GetNode<NavMover>("NavMover");
        _playerInput = player.GetNode<PlayerInput>("PlayerInput");
        var cameraRig = GetNode<CameraRig>("CameraRig");
        var marker = GetNode<ClickMarker>("ClickMarker");

        GameSettings settings;
        MapDefinition map;
        try
        {
            settings = GameSettings.Parse(ResFile.ReadText(SettingsPath));
            var tiles = TileCatalog.Parse(ResFile.ReadText(TileCatalogPath));
            map = MapParser.Parse(ResFile.ReadText(MapPath), tiles);
        }
        catch (Exception ex) when (ex is MapFormatException or FormatException or System.IO.IOException)
        {
            GD.PushError($"Failed to load game data: {ex.Message}");
            return;
        }

        using (var library = TileLibrary.Build(map.Tiles))
            TerrainBuilder.Populate(terrain, water, library, MapLayout.Build(map));

        // Spawn a little above the surface; the body settles onto the ground on its first physics frames.
        player.GlobalPosition = MapLayout.CellCenter(map, map.Spawn).ToGodot() + Vector3.Up * 0.3f;
        mover.MoveSpeed = settings.Movement.MoveSpeed;
        _playerInput.Configure(settings.Movement);
        _playerInput.InputEnabled = false;
        _playerInput.DestinationIssued += marker.ShowAt;

        cameraRig.Target = player;
        cameraRig.Configure(settings.Camera);

        _navRegion.NavigationMesh = NavMeshBaker.CreateNavigationMesh();
        _navRegion.BakeFinished += OnNavBaked;
        GD.Print($"Loaded map '{map.Name}' ({map.Width}×{map.Depth}); baking navmesh…");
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

    private void OnNavBaked()
    {
        int polygons = _navRegion.NavigationMesh.GetPolygonCount();
        if (polygons == 0)
        {
            GD.PushError("Navmesh bake produced no polygons; click-to-move is disabled.");
            return;
        }
        _playerInput.InputEnabled = true;
        GD.Print($"Navmesh ready ({polygons} polygons).");
    }
}
