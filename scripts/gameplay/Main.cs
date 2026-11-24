using Game.Core.Actors;
using Game.Core.Combat;
using Game.Core.Config;
using Game.Core.Dialogue;
using Game.Core.Items;
using Game.Core.Map;
using Game.Core.Session;
using Game.Dialogue;
using Game.Gameplay.Actors;
using Game.Gameplay.Camera;
using Game.Gameplay.Fx;
using Game.Gameplay.Items;
using Game.Gameplay.Player;
using Game.Gameplay.Services;
using Game.Gameplay.Util;
using Game.Gameplay.World;
using Game.Ui;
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
    [Export(PropertyHint.File, "*.json")] public string ItemCatalogPath { get; set; } = "res://data/items/items.json";
    [Export(PropertyHint.File, "*.json")] public string CharacterCatalogPath { get; set; } = "res://data/dialogue/characters.json";
    [Export(PropertyHint.Dir)] public string ShopFolder { get; set; } = "res://data/shops";

    private readonly IRandomSource _rng = new SystemRandomSource();
    private NavigationRegion3D _navRegion = null!;
    private PlayerCharacter _player = null!;
    private PlayerInput _playerInput = null!;
    private MonsterSpawner _spawner = null!;
    private GroundItems _groundItems = null!;
    private MapDefinition _map = null!;
    private ItemCatalog _items = null!;
    private DialogueScene _dialogue = null!;
    private Hud _hud = null!;

    /// <summary>Raised once the world is built, navigation is ready and monsters are placed.</summary>
    public event Action? WorldReady;

    public PlayerCharacter Player => _player;
    public MonsterSpawner Spawner => _spawner;
    public GroundItems GroundItems => _groundItems;
    public MessageLog Log { get; } = new();
    public SaveController SaveController { get; private set; } = null!;
    public DialogueScene Dialogue => _dialogue;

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
        _groundItems = GetNode<GroundItems>("GroundItems");
        var hud = _hud = GetNode<Hud>("Hud");
        _dialogue = GetNode<DialogueScene>("Dialogue");
        SaveController = GetNode<SaveController>("SaveController");

        GameSettings settings;
        PlayerDefinition playerDefinition;
        CharacterCatalog cast;
        try
        {
            settings = GameSettings.Parse(ResFile.ReadText(SettingsPath));
            var tiles = TileCatalog.Parse(ResFile.ReadText(TileCatalogPath));
            _map = MapParser.Parse(ResFile.ReadText(MapPath), tiles);
            playerDefinition = PlayerDefinition.Parse(ResFile.ReadText(PlayerPath));
            _items = ItemCatalog.Parse(ResFile.ReadText(ItemCatalogPath));
            cast = CharacterCatalog.Parse(ResFile.ReadText(CharacterCatalogPath));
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
        _player.Configure(playerDefinition, settings.Progression, _items, _rng);
        _player.Mover.MoveSpeed = settings.Movement.MoveSpeed;
        _player.Animation.WalkReferenceSpeed = settings.Movement.MoveSpeed;
        _player.Message += (text, kind) => Log.Add(text, kind);
        Log.Added += m => GD.Print(m.Text);
        _playerInput.Configure(settings.Movement);
        _playerInput.InputEnabled = false;
        _playerInput.DestinationIssued += marker.ShowAt;

        hud.Bind(_player, Log);
        SaveController.Bind(_player, Log, MapPath.GetFile().GetBaseName());
        _spawner.MonsterKilled += OnMonsterKilled;

        _dialogue.Configure(cast, GameState.Of(this).Flags, settings.Dialogue);
        _dialogue.Started += () => _hud.Visible = false;
        _dialogue.Finished += () => _hud.Visible = true;
        _player.TalkRequested += OnTalkRequested;
        _dialogue.ShopRequested += OpenShop;
        try
        {
            SpawnNpcsAndTriggers();
        }
        catch (Exception ex) when (ex is FormatException or System.IO.IOException)
        {
            GD.PushError($"Failed to place NPCs: {ex.Message}");
        }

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
        Log.Add($"Welcome to {_map.Name}.", MessageKind.System);
        WorldReady?.Invoke();
    }

    private void OnMonsterKilled(Monster monster)
    {
        if (monster.Killer != _player)
            return;
        Log.Add($"You defeated {monster.DisplayName}.", MessageKind.Combat);
        _groundItems.DropZeny(Loot.RollZeny(monster.Definition.Zeny, _rng), monster.GlobalPosition);
        foreach (var drop in Loot.Roll(monster.Definition.Drops, _rng))
        {
            if (_items.TryGet(drop.ItemId, out var item))
                _groundItems.Drop(item, drop.Count, monster.GlobalPosition);
            else
                GD.PushWarning($"{monster.Definition.Id} drops unknown item '{drop.ItemId}'.");
        }
    }

    private void SpawnNpcsAndTriggers()
    {
        var sheets = new Dictionary<string, Game.Core.Sprites.SpriteSheetDefinition>();
        foreach (var def in _map.Npcs)
        {
            if (!sheets.TryGetValue(def.Sprite, out var sheet))
                sheets[def.Sprite] = sheet = Game.Core.Sprites.SpriteSheetDefinition.Parse(ResFile.ReadText(def.Sprite));
            var npc = Npc.Create(def, sheet);
            AddChild(npc);
            npc.GlobalPosition = MapLayout.CellCenter(_map, new GridPoint(def.X, def.Z)).ToGodot();
        }

        foreach (var def in _map.Triggers)
        {
            var trigger = StoryTrigger.Create(def);
            AddChild(trigger);
            trigger.GlobalPosition = MapLayout.CellCenter(_map, new GridPoint(def.X, def.Z)).ToGodot();
            trigger.Entered += OnTriggerEntered;
        }
    }

    private void OnTalkRequested(Npc npc)
    {
        npc.FaceToward(_player.GlobalPosition);
        if (!_dialogue.Play(npc.Definition.Dialogue))
        {
            npc.ResetFacing();
            return;
        }

        void ResetFacingOnce()
        {
            _dialogue.Finished -= ResetFacingOnce;
            if (IsInstanceValid(npc)) npc.ResetFacing();
        }
        _dialogue.Finished += ResetFacingOnce;
    }

    /// <summary>A dialogue's <c>shop</c> command: data/shops/{id}.json opens in the shop window.</summary>
    private void OpenShop(string shopId)
    {
        ShopDefinition shop;
        try
        {
            shop = ShopDefinition.Parse(ResFile.ReadText($"{ShopFolder}/{shopId}.json"), _items);
        }
        catch (Exception ex) when (ex is FormatException or System.IO.IOException)
        {
            GD.PushError($"Can't open shop '{shopId}': {ex.Message}");
            return;
        }
        _hud.OpenShop(shop);
    }

    private void OnTriggerEntered(StoryTrigger trigger)
    {
        var flags = GameState.Of(this).Flags;
        if (trigger.Definition.Flag is { } flag && flags.Get(flag))
            return;
        if (_player.IsDead || _dialogue.IsPlaying)
            return;
        _player.ClearOrders();
        _player.Mover.Stop();
        if (_dialogue.Play(trigger.Definition.Dialogue) && trigger.Definition.Flag is { } once)
            flags.Set(once);
    }
}
