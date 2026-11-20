using Godot;
using FileAccess = Godot.FileAccess;

namespace Game.Gameplay.Util;

public static class ResFile
{
    /// <summary>
    /// Reads a text file through Godot's FileAccess. res:// paths live inside the exported .pck,
    /// so System.IO can't open them in a build; FileAccess works in both editor and export.
    /// </summary>
    public static string ReadText(string path)
    {
        using var file = FileAccess.Open(path, FileAccess.ModeFlags.Read)
            ?? throw new System.IO.FileNotFoundException($"Cannot open '{path}': {FileAccess.GetOpenError()}");
        return file.GetAsText();
    }
}
