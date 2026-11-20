using Game.Core.Session;
using Godot;
using FileAccess = Godot.FileAccess;

namespace Game.Gameplay.Services;

/// <summary>
/// Autoload: reads and writes the save file at user://savegame.json (on Windows that's
/// %APPDATA%/Godot/app_userdata/Ragnarok Style/). Writes go to a temp file first and are then renamed,
/// so a crash mid-write never leaves a half-written save.
/// </summary>
public partial class SaveService : Node
{
    public const string NodePath = "/root/SaveService";
    public const string SavePath = "user://savegame.json";
    private const string TempPath = "user://savegame.json.tmp";

    public static SaveService Of(Node anyNode) => anyNode.GetNode<SaveService>(NodePath);

    public bool HasSave => FileAccess.FileExists(SavePath);

    /// <summary>Returns null on success, otherwise an error message.</summary>
    public string? Write(SaveData data)
    {
        string json = SaveSerializer.Serialize(data);
        using (var file = FileAccess.Open(TempPath, FileAccess.ModeFlags.Write))
        {
            if (file is null)
                return $"Couldn't write save: {FileAccess.GetOpenError()}";
            file.StoreString(json);
        }

        var dir = DirAccess.Open("user://");
        if (dir is null)
            return "Couldn't open the save folder.";
        if (dir.FileExists("savegame.json"))
            dir.Remove("savegame.json");
        var err = dir.Rename("savegame.json.tmp", "savegame.json");
        return err == Error.Ok ? null : $"Couldn't finish writing save: {err}";
    }

    /// <summary>Reads the save. On failure returns null and sets <paramref name="error"/>.</summary>
    public SaveData? Read(out string? error)
    {
        error = null;
        if (!HasSave)
        {
            error = "No save file yet.";
            return null;
        }
        using var file = FileAccess.Open(SavePath, FileAccess.ModeFlags.Read);
        if (file is null)
        {
            error = $"Couldn't read save: {FileAccess.GetOpenError()}";
            return null;
        }
        try
        {
            return SaveSerializer.Deserialize(file.GetAsText());
        }
        catch (FormatException ex)
        {
            error = ex.Message;
            return null;
        }
    }
}
