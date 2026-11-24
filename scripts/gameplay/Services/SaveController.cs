using Game.Core.Session;
using Game.Gameplay.Actors;
using Godot;

namespace Game.Gameplay.Services;

/// <summary>
/// Quick save (F5) and quick load (F9) for the current scene: gathers player, inventory, equipment, zeny and flags into
/// <see cref="SaveData"/> and hands it to <see cref="SaveService"/>. Monsters and ground items aren't saved.
/// </summary>
public partial class SaveController : Node
{
    public const string SaveAction = "save_game";
    public const string LoadAction = "load_game";

    private PlayerCharacter? _player;
    private MessageLog? _log;
    private string _mapId = "";

    public void Bind(PlayerCharacter player, MessageLog log, string mapId)
    {
        _player = player;
        _log = log;
        _mapId = mapId;
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (_player is null)
            return;
        if (@event.IsActionPressed(SaveAction))
            Save();
        else if (@event.IsActionPressed(LoadAction))
            Load();
        else
            return;
        GetViewport().SetInputAsHandled();
    }

    public bool Save()
    {
        if (_player is null)
            return false;
        if (_player.IsDead)
        {
            _log?.Add("You can't save while defeated.", MessageKind.System);
            return false;
        }

        var data = new SaveData(
            SaveData.CurrentVersion,
            DateTimeOffset.Now,
            _mapId,
            _player.ToSave(),
            _player.Inventory.Contents().Select(c => new InventorySlotSave(c.Slot, c.Stack.ItemId, c.Stack.Count)).ToList(),
            new Dictionary<string, bool>(GameState.Of(this).Flags.All),
            _player.Wallet.Zeny,
            _player.Equipment.ToSave());

        string? error = SaveService.Of(this).Write(data);
        _log?.Add(error ?? "Game saved.", MessageKind.System);
        return error is null;
    }

    public bool Load()
    {
        if (_player is null)
            return false;
        var data = SaveService.Of(this).Read(out string? error);
        if (data is null)
        {
            _log?.Add(error ?? "Couldn't load.", MessageKind.System);
            return false;
        }
        if (!string.IsNullOrEmpty(data.Map) && data.Map != _mapId)
            _log?.Add($"Save is from map '{data.Map}'; loading it here anyway.", MessageKind.System);

        var problems = _player.ApplySave(data.Player, data.Inventory, data.Zeny, data.Equipment ?? new Dictionary<string, string>());
        GameState.Of(this).Flags.Restore(data.Flags);
        foreach (var p in problems)
            _log?.Add($"Save: skipped {p}.", MessageKind.System);
        _log?.Add($"Game loaded (saved {data.SavedAt.LocalDateTime:g}).", MessageKind.System);
        return true;
    }
}
